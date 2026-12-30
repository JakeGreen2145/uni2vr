// Included by core.cpp. Both APIs share prediction, acquisition and layer submission.
static bool Bind12(void* texture, XrGraphicsBindingD3D12KHR& binding) {
    XrGraphicsRequirementsD3D12KHR gr{XR_TYPE_GRAPHICS_REQUIREMENTS_D3D12_KHR};
    gr.minFeatureLevel = D3D_FEATURE_LEVEL_11_0;
    if (!g_sim) {
        PFN_xrGetD3D12GraphicsRequirementsKHR req = nullptr;
        if (XRC(xrGetInstanceProcAddr(g_inst, "xrGetD3D12GraphicsRequirementsKHR",
                reinterpret_cast<PFN_xrVoidFunction*>(&req))) != XR_SUCCESS || !req ||
                XRC(req(g_inst, g_sys, &gr)) != XR_SUCCESS) return false;
    }
    auto b = g_d3d12.BindExternal(static_cast<IUnknown*>(texture), g_deviceGeneration,
        g_sim ? nullptr : &gr.adapterLuid, gr.minFeatureLevel);
    if (!b.device) {
        Log("D3D12 device or direct queue unavailable. Check the headset adapter and feature level 0x%x", gr.minFeatureLevel);
        return false;
    }
    binding.device = b.device;
    binding.queue = b.queue;
    Log("D3D12 using a dedicated direct queue on the Unity device");
    return true;
}

static bool CreateEyes12(FrameResult& xr, ID3D12Device* device) {
    constexpr DXGI_FORMAT format = DXGI_FORMAT_R8G8B8A8_UNORM_SRGB;
    if (!g_sim) {
        uint32_t n = 0;
        if (!xr.Check("xrEnumerateSwapchainFormats", xrEnumerateSwapchainFormats(g_ses, 0, &n, nullptr)) || !n) return false;
        std::vector<int64_t> formats(n);
        if (!xr.Check("xrEnumerateSwapchainFormats", xrEnumerateSwapchainFormats(g_ses, n, &n, formats.data()))) return false;
        bool rgba = false;
        for (auto f : formats) rgba |= f == format;
        if (!rgba) return xr.Issue("D3D12 requires RGBA8 sRGB", XR_ERROR_SWAPCHAIN_FORMAT_UNSUPPORTED);
    }
    uni2vr::D3D12Graphics::Chain chains[2]{};
    std::vector<ID3D12Resource*> raw[2];
    ComPtr<ID3D12Resource> sim[2];
    for (int i = 0; i < 2; ++i) {
        Target& t = g_tgt[i];
        t.w = t.sw = g_w;
        t.h = t.sh = g_h;
        if (g_sim) {
            D3D12_HEAP_PROPERTIES heap{};
            heap.Type = D3D12_HEAP_TYPE_DEFAULT;
            heap.CreationNodeMask = heap.VisibleNodeMask = 1;
            D3D12_RESOURCE_DESC d{};
            d.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
            d.Width = g_w;
            d.Height = g_h;
            d.DepthOrArraySize = d.MipLevels = 1;
            d.SampleDesc.Count = 1;
            d.Format = format;
            d.Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;
            HRESULT hr = device->CreateCommittedResource(&heap, D3D12_HEAP_FLAG_NONE, &d,
                D3D12_RESOURCE_STATE_RENDER_TARGET, nullptr, IID_PPV_ARGS(&sim[i]));
            if (FAILED(hr)) return xr.Issue("D3D12 simulator texture", hr, i);
            raw[i].push_back(sim[i].Get());
        } else {
            XrSwapchainCreateInfo ci{XR_TYPE_SWAPCHAIN_CREATE_INFO};
            ci.usageFlags = XR_SWAPCHAIN_USAGE_COLOR_ATTACHMENT_BIT | XR_SWAPCHAIN_USAGE_TRANSFER_DST_BIT;
            ci.format = format;
            ci.sampleCount = ci.faceCount = ci.arraySize = ci.mipCount = 1;
            ci.width = g_w;
            ci.height = g_h;
            if (!xr.Check("xrCreateSwapchain", xrCreateSwapchain(g_ses, &ci, &t.sc), i)) return false;
            uint32_t n = 0;
            if (!xr.Check("xrEnumerateSwapchainImages", xrEnumerateSwapchainImages(t.sc, 0, &n, nullptr), i) || !n) return false;
            std::vector<XrSwapchainImageD3D12KHR> images(n, {XR_TYPE_SWAPCHAIN_IMAGE_D3D12_KHR});
            if (!xr.Check("xrEnumerateSwapchainImages", xrEnumerateSwapchainImages(t.sc, n, &n,
                    reinterpret_cast<XrSwapchainImageBaseHeader*>(images.data())), i)) return false;
            for (auto& image : images) raw[i].push_back(image.texture);
        }
        t.imageCount12 = static_cast<uint32_t>(raw[i].size());
        chains[i] = {raw[i].data(), t.imageCount12, format};
    }
    if (!g_d3d12.Resize(chains, &xr) || !g_d3d12.CreateExternal()) return xr.Issue("D3D12 color targets", E_FAIL);
    if (g_sim && !g_d3d12.EnableSnapshots()) Log("D3D12 simulator snapshots unavailable");
    return true;
}

// Called on Unity's main thread. The borrowed pair is the only resource shared
// between queues. Keep the ticket open until Unity's completion fence passes.
API int guvr_borrow12(int token, void** left, void** right) {
    auto t = g_frames.PreparingFrame(token);
    ID3D12Resource* textures[2]{};
    if (!g_dx12 || !t || !g_d3d12.Borrow(g_frames, *t, textures, g_runtime->Result())) return 0;
    if (g_sim && (g_simFrames == 1 || g_simFrames % 300 == 0)) {
        g_d3d12.ReadSnapshots([](int eye, const BYTE* data, UINT pitch) {
            SaveBmp(g_tgt[eye], eye ? L"sim_right.bmp" : L"sim_left.bmp", data, pitch);
        });
    }
    if (g_sim && g_simFrames % 300 == 299) g_d3d12.RequestSnapshot();
    *left = textures[0];
    *right = textures[1];
    return 1;
}

API void guvr_submit12(int token, int complete) {
    auto t = g_frames.PreparingFrame(token);
    if (!g_dx12 || !t) return;
    if (complete > 0 && !g_d3d12.Complete(g_frames, *t)) complete = -1;
    if (complete < 0) {
        g_runtime->Result().Issue("D3D12 Unity handoff failed", E_FAIL);
        g_runtime->Result().restart = true;
    }
    if (!g_frames.Publish(token) || !g_d3d12.ConsumeExternal(token, g_frames)) return;
    ReportFrame();
    SetEvent(g_done);
    if (complete < 0) {
        DropSession();
        g_state = Failed;
        guvr_status("D3D12 texture handoff failed. Disable Direct3D 12 and restart the game.");
    }
}
