# OpenXR depth checks

Run `tests\depth\run.cmd` from a Visual Studio C++ developer prompt (x86 or x64).
Without a configured compiler the script locates Visual Studio and selects x64.
It uses the Windows SDK shader compiler and .NET Framework C# compiler. It does
not start Unity, create a graphics device or load an OpenXR runtime.

The camera script exercises the managed capture and passes its packed record to
a test DLL. It checks the default-off setting and round-trips a full event token.
The native suite uses the shared coordinator and scripted XR calls to check
late depth publication alongside gaze and visibility, stale callback rejection,
portal fallback, paired projection chains, format selection, shader compilation
and motion history. The failure scripts check the 1 ms depth wait and 1 ms
cleanup wait, retirement after three consecutive failed depth attempts, and
single submission on runtime rejection. They also verify that session loss
and failed retirement still require a restart.

## Live validation still needed

Depth defaults to off. For a controlled test, set `SubmitDepth=1`,
`ReticleShow=never` and `AimBeam=0` in the game profile before startup.
Pairs with a reticle or laser stay color-only because those draws leave the
world depth unchanged. Use a D3D11 built-in forward camera with HDR off, one
non-MSAA world target per eye, no command buffers or image effects, no temporal
jitter and matching source and output dimensions. Use 100% resolution and
fully tracked views. A custom portal projection stays color-only. The Unity build must expose
[GetNativeDepthBufferPtr](https://docs.unity3d.com/jp/current/ScriptReference/RenderTexture.GetNativeDepthBufferPtr.html),
the reversed-Z flag and the camera inspection methods. The runtime must expose
[composition depth](https://registry.khronos.org/OpenXR/specs/1.0/man/html/XrCompositionLayerDepthInfoKHR.html)
and a usable D32 or D24 swapchain. Unsupported pairs stay color-only.

Check for the first accepted depth pair in the log. Confirm vertical alignment
and near/far values against asymmetric geometry at measured distances at two
world scales. Verify both eyes after resize, recenter and session restart.
Inspect performance separately because fetching current Unity pointers can
synchronize the render thread. Offline compilation cannot establish image
contents, compositor behavior or timing on a device.

[SpaceWarp](https://registry.khronos.org/OpenXR/specs/1.1/man/html/XrCompositionLayerSpaceWarpInfoFB.html)
remains gated off in the live adapter. No verified producer supplies released
per-eye RGB NDC motion images with previous object transforms and tracking
origin history. The conditional chain builder only accepts motion at the
runtime-recommended size matching the submitted depth. A producer and a
device test are required before negotiating the extension in a live session.
