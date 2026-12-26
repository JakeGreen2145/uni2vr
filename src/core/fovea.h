// "Foveated Rendering": the outer parts of each eye are shaded in blocks of 2x2 pixels, what the headset never shows in 4x4, the middle stays as it is. Outlines keep their full resolution, only colours get coarser.
// Direct3D 11 itself cannot do that, NVIDIA cards from GTX 16 and RTX on can (Variable Rate Shading through NVAPI, https://github.com/NVIDIA/nvapi). Elsewhere the option does nothing.
// Nothing here touches a game while the option is off: the hook is set the first time it is switched on, and it acts only between the marks around an eye (events 128, 129 and 130).
typedef void* (__cdecl* FNvQuery)(unsigned); typedef int(__cdecl* FNvInit)();
struct NvRate { bool on; int table[16]; }; struct NvRates { UINT version, count; NvRate* rate; }; struct NvRateView { UINT version; DXGI_FORMAT format; int dimension; UINT mip, first, size; };
typedef int(__cdecl* FNvRates)(IUnknown*, NvRates*); typedef int(__cdecl* FNvMakeView)(ID3D11Device*, ID3D11Resource*, NvRateView*, ID3D11View**); typedef int(__cdecl* FNvSetView)(IUnknown*, ID3D11View*);
static FNvRates nv_rates; static FNvMakeView nv_make; static FNvSetView nv_set; static ID3D11Device* g_fovDev; static int g_fovState;   // 0 not tried, 1 works, 2 not here
static std::atomic<int> g_fovW{0}, g_fovH{0}; static int g_fovEye = -1; static int g_fovSet; static bool g_fovLate; static unsigned g_fovHits;   // set: 0 off, 1 coarse outside, 2 only the unseen part. late: this eye is drawn with deferred shading
static float g_fovReal[2][4], g_fovDrawn[2][4];   // tangents left, right, up, down: what the headset shows, and what is drawn
struct FovMap { int w = 0, h = 0; float key[8] = {}; ComPtr<ID3D11Texture2D> tex; ComPtr<ID3D11View> view; }; static FovMap g_fovMap[2];
static void FovOff(ID3D11DeviceContext* c) { if (!g_fovSet) return; g_fovSet = 0; NvRates d = {(UINT)sizeof(NvRates) | 1 << 16, 0, nullptr}; NvRate r = {}; d.rate = &r; nv_rates(c, &d); nv_set(c, nullptr); }
static bool FovMake(FovMap& m, int eye, int w, int h) {
    float key[8]; memcpy(key, g_fovReal[eye], 16); memcpy(key + 4, g_fovDrawn[eye], 16); bool same = m.view && m.w == w && m.h == h; for (int i = 0; i < 8; i++) if (fabsf(key[i] - m.key[i]) > .02f) same = false; if (same) return true;
    const float *see = key, *all = key + 4; if (all[1] - all[0] < .2f || all[2] - all[3] < .2f) return false; int tw = (w + 15) / 16, th = (h + 15) / 16, n[3] = {}; std::vector<BYTE> t(tw * th);
    for (int y = 0; y < th; y++) for (int x = 0; x < tw; x++) {   // Unity keeps its pictures upside down: the first row is the lowest
        float a = all[0] + (all[1] - all[0]) * (x + .5f) * 16 / w, b = all[3] + (all[2] - all[3]) * (y + .5f) * 16 / h, r = sqrtf(a * a + b * b), e = .04f;
        int k = a < see[0] - e || a > see[1] + e || b > see[2] + e || b < see[3] - e ? 2 : r > .6f ? 1 : 0;   /* 4x4 in sight tears surfaces open: the colour is taken from the middle of a block, which may lie beside the surface */ t[y * tw + x] = (BYTE)k; n[k]++;
    }
    m = FovMap(); CD3D11_TEXTURE2D_DESC d(DXGI_FORMAT_R8_UINT, tw, th, 1, 1, D3D11_BIND_SHADER_RESOURCE); if (FAILED(g_dev->CreateTexture2D(&d, nullptr, &m.tex))) return false;
    g_ctx->UpdateSubresource(m.tex.Get(), 0, nullptr, t.data(), tw, 0);   // not as initial data: the driver then takes the map for empty and shades everything fine, without an error
    NvRateView v = {(UINT)sizeof(NvRateView) | 1 << 16, DXGI_FORMAT_R8_UINT, 4, 0, 0, 0}; int r = nv_make(g_dev.Get(), m.tex.Get(), &v, &m.view); if (r || !m.view) { Log("foveated rendering: not possible with this graphics card (%d)", r); g_fovState = 2; return false; }
    m.w = w; m.h = h; memcpy(m.key, key, sizeof key); Log("foveated rendering: eye %d, %dx%d, %d %% fine, %d %% in 2x2, %d %% in 4x4", eye, w, h, n[0] * 100 / (tw * th), n[1] * 100 / (tw * th), n[2] * 100 / (tw * th)); return true;
}
// Deferred shading: light, decals and everything else that reads the depth picture works pixel by pixel. In blocks it takes the depth of a neighbour: white lines along edges, flickering decals on the floor.
// Such a pass does not write depth, the world itself does. Games without deferred shading are not affected.
static void FovRate(ID3D11DeviceContext* c, ID3D11DepthStencilState* s) {
    int want = 1; if (g_fovLate && s) { D3D11_DEPTH_STENCIL_DESC d; s->GetDesc(&d); if (!d.DepthEnable || d.DepthWriteMask == D3D11_DEPTH_WRITE_MASK_ZERO) want = 2; } if (g_fovSet == want) return;
    NvRate r = {true, {5, want == 2 ? 5 : 8, 11}}; for (int i = 3; i < 16; i++) r.table[i] = 5; NvRates d = {(UINT)sizeof(NvRates) | 1 << 16, 1, &r}; int a = nv_rates(c, &d), b = a || g_fovSet ? a : nv_set(c, g_fovMap[g_fovEye].view.Get());
    if (a || b) { Log("foveated rendering: refused (%d, %d)", a, b); g_fovSet = 1; FovOff(c); g_fovState = 2; g_fovEye = -1; return; } g_fovSet = want; if (!g_fovHits++) Log("foveated rendering: at work");
}
// Only where the world is drawn: a picture of the size of the eye, together with a depth picture. Shadow maps, small pictures and effects on the finished picture stay fine.
static void FovSee(ID3D11DeviceContext* c, ID3D11RenderTargetView* const* rt, UINT n, ID3D11DepthStencilView* ds) {
    ID3D11View* v = ds; if (rt && n && n < 9 && rt[0]) v = rt[0]; else ds = nullptr; int w = g_fovW, h = g_fovH; bool eye = false;
    if (ds) { ComPtr<ID3D11Resource> r; ComPtr<ID3D11Texture2D> t; v->GetResource(&r); if (r && SUCCEEDED(r.As(&t))) { D3D11_TEXTURE2D_DESC d; t->GetDesc(&d); eye = (int)d.Width == w && (int)d.Height == h; } }
    if (!eye || c->GetType() != D3D11_DEVICE_CONTEXT_IMMEDIATE) { if (c->GetType() == D3D11_DEVICE_CONTEXT_IMMEDIATE) FovOff(c); return; }
    if (n > 2 && !g_fovLate) { g_fovLate = true; static bool told; if (!told) { told = true; Log("foveated rendering: deferred shading, light and decals stay fine"); } } ComPtr<ID3D11DepthStencilState> st; UINT ref; c->OMGetDepthStencilState(&st, &ref); FovRate(c, st.Get());
}
typedef void(STDMETHODCALLTYPE* FOm)(ID3D11DeviceContext*, UINT, ID3D11RenderTargetView* const*, ID3D11DepthStencilView*); static FOm o_om;
typedef void(STDMETHODCALLTYPE* FOmu)(ID3D11DeviceContext*, UINT, ID3D11RenderTargetView* const*, ID3D11DepthStencilView*, UINT, UINT, ID3D11UnorderedAccessView* const*, const UINT*); static FOmu o_omu;
static void STDMETHODCALLTYPE h_om(ID3D11DeviceContext* c, UINT n, ID3D11RenderTargetView* const* r, ID3D11DepthStencilView* d) { o_om(c, n, r, d); if (g_fovEye >= 0 && GetCurrentThreadId() == g_rendId) FovSee(c, r, n, d); }
static void STDMETHODCALLTYPE h_omu(ID3D11DeviceContext* c, UINT n, ID3D11RenderTargetView* const* r, ID3D11DepthStencilView* d, UINT s, UINT u, ID3D11UnorderedAccessView* const* a, const UINT* i) { o_omu(c, n, r, d, s, u, a, i); if (g_fovEye >= 0 && n != D3D11_KEEP_RENDER_TARGETS_AND_DEPTH_STENCIL && GetCurrentThreadId() == g_rendId) FovSee(c, r, n, d); }
typedef void(STDMETHODCALLTYPE* FOds)(ID3D11DeviceContext*, ID3D11DepthStencilState*, UINT); static FOds o_ods;
static void STDMETHODCALLTYPE h_ods(ID3D11DeviceContext* c, ID3D11DepthStencilState* s, UINT r) { o_ods(c, s, r); if (g_fovLate && g_fovSet && g_fovEye >= 0 && GetCurrentThreadId() == g_rendId && c->GetType() == D3D11_DEVICE_CONTEXT_IMMEDIATE) FovRate(c, s); }
static bool FovInit() {
    if (g_fovDev != g_dev.Get()) { g_fovDev = g_dev.Get(); g_fovMap[0] = g_fovMap[1] = FovMap(); } if (g_fovState) return g_fovState == 1; g_fovState = 2; if (g_dev9) { Log("foveated rendering: not in Direct3D 9 games"); return false; }
    HMODULE m = LoadLibraryExW(sizeof(void*) == 8 ? L"nvapi64.dll" : L"nvapi.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32); auto q = m ? (FNvQuery)GetProcAddress(m, "nvapi_QueryInterface") : nullptr; auto init = q ? (FNvInit)q(0x0150e828) : nullptr;
    if (init && !init()) { nv_rates = (FNvRates)q(0x34f7938f); nv_make = (FNvMakeView)q(0x99ca2dff); nv_set = (FNvSetView)q(0x1b0c2f83); } if (!nv_rates || !nv_make || !nv_set) { Log("foveated rendering: needs an NVIDIA card, GTX 16 or RTX"); return false; }
    MH_Initialize(); void** t = *(void***)g_ctx.Get(); auto hook = [](void* f, void* h, void** o) { MH_STATUS s = MH_CreateHook(f, h, o); return s == MH_OK && MH_EnableHook(f) == MH_OK; };
    if (!hook(t[33], (void*)h_om, (void**)&o_om) || !hook(t[34], (void*)h_omu, (void**)&o_omu) || !hook(t[36], (void*)h_ods, (void**)&o_ods)) { Log("foveated rendering: hook failed"); return false; } g_fovState = 1; return true;
}
// render thread: 0 and 1 an eye begins, 2 it is done
static void FovMark(int k) {
    if (k > 1) { if (g_fovEye >= 0 || g_fovSet) { g_fovEye = -1; if (g_ctx && nv_rates) FovOff(g_ctx.Get()); } return; } if (!g_dev || g_fovW < 64 || !FovInit()) return; g_rendId = GetCurrentThreadId(); if (!FovMake(g_fovMap[k], k, g_fovW, g_fovH)) return;
    if (g_fovSet) FovOff(g_ctx.Get()); g_fovEye = k; g_fovLate = false; ID3D11RenderTargetView* r = nullptr; ComPtr<ID3D11DepthStencilView> d; g_ctx->OMGetRenderTargets(1, &r, &d); FovSee(g_ctx.Get(), &r, 1, d.Get()); if (r) r->Release();
}
API void guvr_foveate(int w, int h) { g_fovW = w; g_fovH = h; }   // the size of the eye pictures the marks are about
