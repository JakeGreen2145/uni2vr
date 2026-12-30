# D3D12 color adapter

## Production route

Use **Direct3D 12 (experimental)** in the **View** section of **Display / View** or `Dx12=1` in the game profile. The normal build compiles the D3D12 provider from Windows SDK headers. It uses the existing loader outside the game folder. Direct3D 11 is still the default.

The managed bridge in `Direct12.cs` resolves Unity's public methods in the running player. It checks support for graphics fences and render texture copies before starting. Stripped players can lack these APIs. The provider follows these steps.

1. Obtain the device from the Unity probe's [native texture](https://docs.unity3d.com/ja/current/ScriptReference/Texture.GetNativeTexturePtr.html). Enable [XR_KHR_D3D12_enable](https://registry.khronos.org/OpenXR/specs/1.1-khr/html/xrspec.html#XR_KHR_D3D12_enable), check the runtime's adapter LUID and minimum feature level, then bind a dedicated direct queue on that device. The OpenXR runtime and frame coordinator are shared with D3D11. Each eye uses a single-sample RGBA8 sRGB color attachment and transfer destination.
2. Borrow a pair of provider-owned [external textures](https://docs.unity3d.com/ja/current/ScriptReference/Texture2D.CreateExternalTexture.html) for the exact preparing ticket. Unity blits each eye into a vertically flipped, resolved render texture at the negotiated output size and copies it into its corresponding external texture. The external backing is RGBA8 typeless. Gamma projects use UNORM views, linear projects use sRGB views. The bridge controls encoding in both cases.
3. Poll [GraphicsFence.passed](https://docs.unity3d.com/ja/current/ScriptReference/Rendering.GraphicsFence-passed.html) at end of frame. Pending work delays the next prediction. Only after the producer finishes can the pair enter the dedicated queue. These resources use [simultaneous access and state decay](https://learn.microsoft.com/en-us/windows/win32/direct3d12/using-resource-barriers-to-synchronize-resource-states-in-direct3d-12#state-decay-to-common). The provider never transitions a Unity-owned eye texture.
4. Consume the same ticket, acquire and wait for each image, copy, and restore both resources before release. The [OpenXR image state contract](https://registry.khronos.org/OpenXR/specs/1.1/man/html/XR_KHR_D3D12_enable-swapchain-image-state.html) requires RENDER_TARGET on both sides. A dedicated queue fence protects command storage and prevents reuse before completion. Only a completed stereo pair can enter the projection.
5. Invalidate before retiring the session. If Unity fails or quits with a producer fence still outstanding, keep that exposed pair alive until process exit. Retire the independent OpenXR resources after draining their queue. A stalled queue retains its resources to avoid GPU use after free.

The live path has no pixel readback. It submits stereo color only. The separate headset menu, HUD, FPS and D3D11 postprocessing are unavailable. The staging blit allows resolution changes without replacing the runtime swapchains. Fence polling can add latency.

## Testing the production route

Run `tests\d3d12\run.cmd warp` on Windows with MSVC and the Windows SDK. The test uses the WARP software adapter, two real D3D12 queues and a scripted runtime. It checks a wrong adapter, ticket identity, duplicate consumption, and every RGBA pixel of two asymmetric images with padded row pitch.

For a headset-free Unity test, enable the profile setting above, close the game and use a D3D12-capable test player you control.

```
build\Uni2VR.exe --start "C:\MyPlayer\MyPlayer.exe" 1 30
```

Check the game log for `D3D12 simulator stereo pair submitted`. Inspect `logs\sim_left.bmp` and `logs\sim_right.bmp` for upright, distinct eye views. Simulator snapshots read back the first successful pair and then every 300 pairs. The simulator exercises the native GPU path without testing the headset runtime. Repeat through **Start in VR** with the target OpenXR runtime and check for `first stereo frame submitted` to verify a live submission.

## Separate Unity plug-in test contract

The optional `UNI2VR_UNITY_PLUGIN` test configuration also exercises the native Unity v7 callback route with scripted Unity interfaces. The launcher uses the external texture route above.

1. Use a legitimate Unity native plug-in registry during graphics initialization. Call `D3D12Graphics::Configure` once. It reserves one event and requests [v7 queue access, command flushing and worker synchronization](https://github.com/Unity-Technologies/NativeRenderingPlugin/blob/master/PluginSource/source/Unity/IUnityGraphicsD3D12.h). A negative event ID disables this provider. Only invoke `Bind`, `Consume` and `RecoverSignal` from that configured Unity submission callback. The host must guarantee callback provenance. An integer ID cannot authenticate the calling thread.
2. The OpenXR owner enables [XR_KHR_D3D12_enable](https://github.com/KhronosGroup/OpenXR-Docs/blob/main/specification/sources/chapters/extensions/khr/khr_d3d12_enable.adoc), queries `xrGetD3D12GraphicsRequirementsKHR`, and passes its LUID and minimum feature level to `Bind` with a new nonzero graphics generation. Use exactly the returned device and queue for `XrGraphicsBindingD3D12KHR`. Reject a null binding. Create separate color attachment and transfer destination chains per eye. For each `Chain`, pass the images in runtime index order, the image count and the typed DXGI format used in `xrCreateSwapchain`. Call `Resize` between tickets. If it fails, keep both old chains and their formats. Retry after GPU completion if work is pending. Pass a `Status*` to receive device loss immediately.
3. Start the existing coordinator with that generation. Pass the exact ticket returned by `Predict` to `Capture` before `Publish`. The coordinator must still return that object from `PreparingFrame(token)`. Copies are rejected even when the token matches. The producer must keep both Unity textures alive and guarantee their declared states after Unity flushes pending work. Preserve the ticket crop in the compositor sub-image. An unsuccessful capture can still publish an empty frame.
4. Keep the reserved event ID fixed. Use [CommandBuffer.IssuePluginEventAndData](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rendering.CommandBuffer.IssuePluginEventAndData.html) with the unchanged coordinator token in the pointer-sized data value. In the callback call `provider.Consume(eventId, token, coordinator)` once and preserve the existing completion event. A true return means the token was consumed. Check `Coordinator::Submitted()` for runtime acceptance. The runtime acquires and waits, calls `Graphics::Write` per usable image, then releases or retires it even on failure. A broken chain requires restart and deferred destruction. Both copies must be accepted before presenting a projection.
5. For shutdown, reset or loss stop scheduling, invalidate the coordinator, and drain outstanding callbacks. Retry `Retire` while it returns false, keeping the provider, Unity interfaces and runtime chains alive. A failed queue signal after execution requires a new configured callback to `RecoverSignal` on the original queue. It never repeats the copy. A [removed device](https://learn.microsoft.com/en-us/windows/win32/api/d3d12/nf-d3d12-id3d12fence-getcompletedvalue) also ends retirement. Never destroy the provider early. Its last-resort guard leaks in-flight storage if the host violates this rule. After retirement destroy the chains and session, then discard the provider.

## Color copies and device loss

Each eye accepts RGBA8 or BGRA8 UNORM (linear or sRGB), or RGBA16 FLOAT. Each OpenXR image must use the negotiated format or its corresponding typeless backing (`R8G8B8A8_TYPELESS`, `B8G8R8A8_TYPELESS` or `R16G16B16A16_TYPELESS`). All images in an eye must have the same extent. Both sides require one mip, one slice and one sample on a single-node device.

For this callback route the Unity source must be typed and match that eye's negotiated format exactly. A typeless source leaves the producer's encoding ambiguous. `CopyResource` copies the full extent 1:1 without converting linear and sRGB values or swapping channels. The source, target and predicted texture dimensions must agree.

Device loss stops the provider. `Resize` and the next `Prepare` report the first removal HRESULT in `Status::loss` and request restart. A fence value of `UINT64_MAX` also indicates loss. If the device reports no failing HRESULT, the provider uses `DXGI_ERROR_DEVICE_REMOVED`. Follow the shutdown sequence above.

## CPU validation

Run `tests\d3d12\run.cmd` from a normal Windows prompt with MSVC x86/x64, Windows SDK and Unity 6 Editor headers. Set `UNITY_PLUGIN_API` to the Editor's `Data\PluginAPI` directory for a custom location. The script uses the integrated `src\core\lifecycle.h` by default. For an independent export, set `UNI2VR_CORE` to the directory containing the shared lifecycle and coordinator headers.

The runner reports a skip if no Unity 6 headers are installed and no SDK path is supplied. A configured invalid path fails the suite.

Both optimized executables exercise the actual adapter and coordinator with scripted Unity interfaces, Windows SDK COM tables and a scripted runtime. They check typed and typeless destinations, mismatched formats, failed chain replacement, copied tickets, invalid predictions and removal first detected during resize or frame preparation. The scripted tests run without opening a game, graphics device or headset.
