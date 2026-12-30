#pragma once
#include "depth.h"
#include <vector>
#include <type_traits>
#include <wrl/client.h>
#include <d3d11.h>
#include <d3dcompiler.h>
#include <openxr/openxr_platform.h>

namespace depth {
using Microsoft::WRL::ComPtr;

// Same source coordinates as the full-screen color pass, without filtering
// across silhouettes. The single Y flip is explicit and relies on 1:1 extents.
constexpr char shader[] =
    "Texture2D<float> z : register(t0);"
    "float main(float4 p:SV_Position):SV_Depth {"
    " uint w,h; z.GetDimensions(w,h);"
    " return z.Load(int3(uint(p.x),h-1-uint(p.y),0)); }";

struct Format { DXGI_FORMAT family, sample; };
inline Format SourceFormat(const D3D11_TEXTURE2D_DESC& d, const Eye& e) {
    if (d.Width != UINT(e.width) || d.Height != UINT(e.height) || d.ArraySize != 1 ||
        d.MipLevels != 1 || d.SampleDesc.Count != 1 || !(d.BindFlags & D3D11_BIND_DEPTH_STENCIL)) return {};
    switch (d.Format) {
    case DXGI_FORMAT_D16_UNORM: case DXGI_FORMAT_R16_TYPELESS:
        return {DXGI_FORMAT_R16_TYPELESS, DXGI_FORMAT_R16_UNORM};
    case DXGI_FORMAT_D24_UNORM_S8_UINT: case DXGI_FORMAT_R24G8_TYPELESS:
        return {DXGI_FORMAT_R24G8_TYPELESS, DXGI_FORMAT_R24_UNORM_X8_TYPELESS};
    case DXGI_FORMAT_D32_FLOAT: case DXGI_FORMAT_R32_TYPELESS:
        return {DXGI_FORMAT_R32_TYPELESS, DXGI_FORMAT_R32_FLOAT};
    case DXGI_FORMAT_D32_FLOAT_S8X24_UINT: case DXGI_FORMAT_R32G8X24_TYPELESS:
        return {DXGI_FORMAT_R32G8X24_TYPELESS, DXGI_FORMAT_R32_FLOAT_X8X24_TYPELESS};
    default: return {};
    }
}

struct Capture {
    Eye eyes[2]{};
    ComPtr<ID3D11Texture2D> source[2];
    void Set(const uni2vr::Ticket& t, const Eye& e) {
        if (e.eye < 0 || e.eye > 1 || !Eligible(t) || !Fits(t, e, e.eye, e.color)) return;
        ComPtr<ID3D11Texture2D> texture;
        if (FAILED(reinterpret_cast<IUnknown*>(e.resource)->QueryInterface(IID_PPV_ARGS(&texture)))) return;
        eyes[e.eye] = e;
        source[e.eye] = texture;
    }
};

template<bool MotionTarget>
struct ImageChain {
    XrSwapchain handle = XR_NULL_HANDLE;
    int w = 0, h = 0;
    bool used = false;
    using View = std::conditional_t<MotionTarget, ID3D11RenderTargetView, ID3D11DepthStencilView>;
    std::vector<ComPtr<View>> images;

    template<class Retire>
    XrResult Drop(Retire retire) {
        images.clear();
        return handle ? retire(handle, used) : XR_SUCCESS;
    }

    template<class Result>
    bool Create(Result& xr, XrSession session, ID3D11Device* device, DXGI_FORMAT format, int width, int height) {
        XrSwapchainCreateInfo ci{XR_TYPE_SWAPCHAIN_CREATE_INFO};
        ci.usageFlags = XR_SWAPCHAIN_USAGE_SAMPLED_BIT | (MotionTarget ?
            XR_SWAPCHAIN_USAGE_COLOR_ATTACHMENT_BIT : XR_SWAPCHAIN_USAGE_DEPTH_STENCIL_ATTACHMENT_BIT);
        ci.format = format;
        ci.width = width; ci.height = height;
        ci.arraySize = ci.mipCount = ci.faceCount = ci.sampleCount = 1;
        XrSwapchain created = XR_NULL_HANDLE;
        if (!xr.Check(MotionTarget ? "create motion" : "create depth", xrCreateSwapchain(session, &ci, &created))) return false;
        handle = created;
        uint32_t n = 0;
        if (!xr.Check(MotionTarget ? "motion images" : "depth images", xrEnumerateSwapchainImages(handle, 0, &n, nullptr)) || !n) return false;
        std::vector<XrSwapchainImageD3D11KHR> list(n, {XR_TYPE_SWAPCHAIN_IMAGE_D3D11_KHR});
        if (!xr.Check(MotionTarget ? "motion images" : "depth images", xrEnumerateSwapchainImages(handle, n, &n,
            reinterpret_cast<XrSwapchainImageBaseHeader*>(list.data()))) || !n || n > list.size()) return false;
        images.resize(n);
        for (uint32_t i = 0; i < n; ++i) {
            if (!list[i].texture) return false;
            HRESULT hr;
            if constexpr (MotionTarget) {
                CD3D11_RENDER_TARGET_VIEW_DESC desc(D3D11_RTV_DIMENSION_TEXTURE2D, format);
                hr = device->CreateRenderTargetView(list[i].texture, &desc, &images[i]);
            } else {
                CD3D11_DEPTH_STENCIL_VIEW_DESC desc(D3D11_DSV_DIMENSION_TEXTURE2D, format);
                hr = device->CreateDepthStencilView(list[i].texture, &desc, &images[i]);
            }
            if (FAILED(hr)) return xr.Issue(MotionTarget ? "motion view" : "depth view", hr);
        }
        w = width; h = height;
        return true;
    }
};

using Chain = ImageChain<false>;

struct Adapter {
    ComPtr<ID3D11PixelShader> ps;
    ComPtr<ID3D11DepthStencilState> always;
    ComPtr<ID3D11Texture2D> copy;

    template<class Result>
    bool Init(Result& xr, ID3D11Device* device) {
        CD3D11_DEPTH_STENCIL_DESC ds(D3D11_DEFAULT);
        ds.DepthEnable = TRUE; ds.DepthWriteMask = D3D11_DEPTH_WRITE_MASK_ALL; ds.DepthFunc = D3D11_COMPARISON_ALWAYS;
        ComPtr<ID3DBlob> code;
        HRESULT hr = D3DCompile(shader, sizeof(shader)-1, nullptr, nullptr, nullptr, "main", "ps_4_0", 0, 0, &code, nullptr);
        if (SUCCEEDED(hr)) hr = device->CreatePixelShader(code->GetBufferPointer(), code->GetBufferSize(), nullptr, &ps);
        if (SUCCEEDED(hr)) hr = device->CreateDepthStencilState(&ds, &always);
        return SUCCEEDED(hr) || xr.Issue("depth shader", hr);
    }

    bool Read(ID3D11Device* device, ID3D11DeviceContext* ctx, const Eye& e, ID3D11Texture2D* src,
              ComPtr<ID3D11ShaderResourceView>& view) {
        D3D11_TEXTURE2D_DESC d{};
        src->GetDesc(&d);
        Format fmt = SourceFormat(d, e);
        if (!fmt.family) return false;
        // Many Unity depth attachments are DSV-only. A whole-resource copy
        // to the same typeless family preserves raw depth, including reversed Z.
        if (d.Format != fmt.family || !(d.BindFlags & D3D11_BIND_SHADER_RESOURCE)) {
            D3D11_TEXTURE2D_DESC old{};
            if (copy) copy->GetDesc(&old);
            if (old.Width != d.Width || old.Height != d.Height || old.Format != fmt.family) {
                CD3D11_TEXTURE2D_DESC tmp(fmt.family, d.Width, d.Height, 1, 1, D3D11_BIND_SHADER_RESOURCE);
                if (FAILED(device->CreateTexture2D(&tmp, nullptr, copy.ReleaseAndGetAddressOf()))) return false;
            }
            ctx->CopyResource(copy.Get(), src);
            src = copy.Get();
        }
        CD3D11_SHADER_RESOURCE_VIEW_DESC sd(D3D11_SRV_DIMENSION_TEXTURE2D, fmt.sample, 0, 1);
        return SUCCEEDED(device->CreateShaderResourceView(src, &sd, &view));
    }

    bool Draw(ID3D11Device* device, ID3D11DeviceContext* ctx, ID3D11VertexShader* vs,
              ID3D11RasterizerState* rs, const Eye& e, ID3D11Texture2D* src, ID3D11DepthStencilView* dst) {
        ComPtr<ID3D11ShaderResourceView> view;
        if (!rs || !vs || !Read(device, ctx, e, src, view)) return false;
        D3D11_VIEWPORT vp{0, 0, float(e.width), float(e.height), 0, 1};
        ctx->OMSetRenderTargets(0, nullptr, dst);
        ctx->OMSetDepthStencilState(always.Get(), 0);
        ctx->RSSetState(rs); ctx->RSSetViewports(1, &vp);
        ctx->IASetInputLayout(nullptr); ctx->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
        ctx->VSSetShader(vs, nullptr, 0); ctx->PSSetShader(ps.Get(), nullptr, 0);
        ctx->PSSetShaderResources(0, 1, view.GetAddressOf());
        ctx->Draw(3, 0);
        ID3D11ShaderResourceView* empty = nullptr;
        ctx->PSSetShaderResources(0, 1, &empty);
        ctx->OMSetRenderTargets(0, nullptr, nullptr);
        ctx->OMSetDepthStencilState(nullptr, 0);
        return SUCCEEDED(device->GetDeviceRemovedReason());
    }

    bool Supports(ID3D11Device* device, const Capture& frame, ID3D11Texture2D* left, ID3D11Texture2D* right) const {
        if (!frame.source[0] || !frame.source[1] ||
            frame.source[0] == frame.source[1] || !left || !right) return false;
        ID3D11Texture2D* color[2] = {left, right};
        for (int i = 0; i < 2; ++i) {
            const auto& e = frame.eyes[i];
            ComPtr<ID3D11Device> a, b;
            frame.source[i]->GetDevice(&a); color[i]->GetDevice(&b);
            D3D11_TEXTURE2D_DESC d{}, c{};
            frame.source[i]->GetDesc(&d); color[i]->GetDesc(&c);
            if (a.Get() != device || b.Get() != device || !SourceFormat(d, e).family ||
                d.Width != c.Width || d.Height != c.Height || c.SampleDesc.Count != 1 || c.ArraySize != 1) return false;
        }
        return true;
    }
};

struct Submission {
    Chain chains[2];
    DXGI_FORMAT format = DXGI_FORMAT_UNKNOWN;
    bool disabled = false, reported = false, rgba16 = false;
    unsigned failures = 0;

    // A lost session or failed GPU retirement leaves remaining handles to session teardown.
    template<class Result, class Retire>
    void Disable(Result& xr, Retire retire) {
        disabled = true;
        for (auto& chain : chains) {
            if (xr.restart) break;
            if (!xr.Check("retire depth", chain.Drop(retire))) xr.restart = true;
        }
    }

    template<class Result, class Retire>
    bool End(Result& xr, XrSession session, XrFrameEndInfo& info, bool withDepth, Retire retire) {
        const bool accepted = xr.End(session, info);
        // Never retry a rejected frame. Future pairs can still use color.
        if (withDepth && !accepted) Disable(xr, retire);
        return accepted;
    }

    template<class Result>
    bool Init(Result& xr, XrSession session) {
        uint32_t n = 0;
        if (!xr.Check("depth formats", xrEnumerateSwapchainFormats(session, 0, &n, nullptr)) || !n) return false;
        std::vector<int64_t> formats(n);
        if (!xr.Check("depth formats", xrEnumerateSwapchainFormats(session, n, &n, formats.data()))) return false;
        for (auto f : formats) {
            if (f == DXGI_FORMAT_R16G16B16A16_FLOAT) rgba16 = true;
            if (f == DXGI_FORMAT_D32_FLOAT) format = DXGI_FORMAT_D32_FLOAT;
            if (!format && f == DXGI_FORMAT_D24_UNORM_S8_UINT) format = DXGI_FORMAT_D24_UNORM_S8_UINT;
        }
        return format != DXGI_FORMAT_UNKNOWN || xr.Issue("no D32/D24 swapchain", 0);
    }

    template<class Result, class Draw, class Retire>
    bool Submit(Result& xr, XrSession session, ID3D11Device* device, const uni2vr::Ticket& ticket,
                const Eye (&eyes)[2], const uintptr_t (&colors)[2], XrCompositionLayerProjectionView (&views)[2],
                XrCompositionLayerDepthInfoKHR (&info)[2], Draw draw, Retire retire) {
        if (disabled || xr.restart) return false;
        const bool attached = Attach(ticket, eyes, colors, views, info, [&](int i) -> XrSwapchain {
            if (!format && !Init(xr, session)) { Disable(xr, retire); return XR_NULL_HANDLE; }
            Chain& t = chains[i];
            const auto& e = eyes[i];
            auto drop = [&] { return t.Drop(retire); };
            if (!t.handle || t.w != e.width || t.h != e.height) {
                if (!xr.Check("retire depth", drop())) { xr.restart = true; return XR_NULL_HANDLE; }
                if (!t.Create(xr, session, device, format, e.width, e.height)) {
                    Disable(xr, retire);
                    return XR_NULL_HANDLE;
                }
            }
            bool ok = xr.Image(i, t.handle, t.images.size(), [&](uint32_t ix) {
                t.used = true;
                return draw(i, t.images[ix].Get());
            }, drop, {1000000, 1000000}); // Optional depth gets 1 ms each for readiness and cleanup.
            // Attach stops on the first failed eye. Count attempted pairs only,
            // so an ineligible frame or a successful left eye cannot mask a bad right eye.
            if (!ok && ++failures >= 3) Disable(xr, retire);
            return ok ? t.handle : XR_NULL_HANDLE;
        });
        if (attached) failures = 0;
        return attached;
    }
};
} // namespace depth
