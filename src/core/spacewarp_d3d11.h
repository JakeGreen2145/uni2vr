#pragma once
#include "spacewarp.h"
#include "depth_d3d11.h"

namespace depth {
// OpenXR motion = CurrNDC.xyz - PrevNDC.xyz. D3D depth already is NDC Z.
// Source textures are bottom-up like the color blit. All history and XR
// targets are top-down. Camera space is right-handed, forward along -Z.
constexpr char flowShader[] = R"(
cbuffer Params : register(b0) {
    float4 rotation;
    float3 translation; float reversed;
    float4 bounds; // left, up, width, down-up
    float2 extent; float2 clipRange; // near, far (metres)
};
Texture2D<float4> current : register(t0);
Texture2D<float4> prior : register(t1);

float4 packEye(float4 p:SV_Position):SV_Target {
    uint w,h;
    current.GetDimensions(w,h);
    uint2 src = min(uint2(p.xy / extent * float2(w,h)), uint2(w-1,h-1));
    src.y = h - 1 - src.y;
    return float4(current.Load(int3(src,0)).rgb, prior.Load(int3(src,0)).r);
}
float warpDepth(float4 p:SV_Position):SV_Depth {
    return current.Load(int3(p.xy,0)).a;
}
// Use the distance from far depth to avoid cancellation at reversed-Z infinity.
float reciprocalMetres(float z) {
    return lerp(1/clipRange.y, 1/clipRange.x, reversed ? z : 1-z);
}
float score(int2 pos, int2 old, float invExpected) {
    if (any(old < 1) || any(old >= int2(extent)-1)) return 100;
    float4 c = current.Load(int3(pos,0));
    float4 h = prior.Load(int3(old,0));
    float3 error = abs(c.rgb-h.rgb) * 4;
    [unroll] for(int i=0; i<4; i++) {
        int2 d = int2(i==0 ? 1 : i==1 ? -1 : 0, i==2 ? 1 : i==3 ? -1 : 0);
        error += abs(current.Load(int3(pos+d,0)).rgb - prior.Load(int3(old+d,0)).rgb);
    }
    return dot(error, float3(.3,.5,.2))/8 + .08 * min(2,abs(reciprocalMetres(h.a)/invExpected-1));
}
float4 flow(float4 p:SV_Position):SV_Target {
    int2 pos = int2(p.xy);
    float z = current.Load(int3(pos,0)).a;
    float distanceNow = 1/reciprocalMetres(z);
    float2 uv = p.xy/extent;
    float3 pointNow = float3(bounds.xy+uv*bounds.zw, -1)*distanceNow;
    float3 q = 2*cross(rotation.xyz,pointNow);
    float3 old = pointNow + rotation.w*q + cross(rotation.xyz,q) + translation;
    float inv = 1/max(clipRange.x,-old.z);
    float2 oldUV = (old.xy*inv-bounds.xy)/bounds.zw;
    float fromFar = (inv-1/clipRange.y)/(1/clipRange.x-1/clipRange.y);
    float oldZ = reversed ? fromFar : 1-fromFar;

    // Predict a static surface analytically. Where it disagrees with the
    // previous image, search a small patch for independent object motion.
    // Keep subpixel camera motion when a match is ambiguous or occluded.
    int2 best = int2(floor(oldUV * extent));
    if (all(pos >= 1) && all(pos < int2(extent)-1) && all(oldUV >= 0) && all(oldUV < 1)) {
        float cost = score(pos,best,inv);
        if (cost > .002) {
            float initial = cost;
            [loop] for(int stepSize=4; stepSize>=1; stepSize>>=1) {
                [unroll] for(int axis=0; axis<2; axis++) {
                    int2 origin = best;
                    int2 d = axis==0 ? int2(stepSize,0) : int2(0,stepSize);
                    [unroll] for(int side=-1; side<=1; side+=2) {
                        int2 test = origin + side*d;
                        float value = score(pos,test,inv);
                        if (value < cost) { cost = value; best = test; }
                    }
                }
            }
            float matchZ = prior.Load(int3(best,0)).a;
            float ratio = reciprocalMetres(matchZ)/inv;
            if (cost < .065 && ratio > .6 && ratio < 1.6) {
                if (cost + .01 < initial && cost < .7*initial) {
                    oldUV = (float2(best)+.5)/extent;
                    oldZ = matchZ;
                } else if (cost == initial && abs(ratio-1) > .025 && cost < .03) {
                    oldZ = matchZ; // a surface approaching along the ray
                }
            }
        }
    }
    return float4(clamp((uv-oldUV)*float2(2,-2),-2,2), z-oldZ, 0);
}
)";

struct FlowParams {
    XrQuaternionf rotation;
    XrVector3f translation;
    float reversed;
    float left, up, width, height, w, h, nearZ, farZ;
};
static_assert(sizeof(FlowParams) == 64);

struct FlowImage {
    ComPtr<ID3D11RenderTargetView> write;
    ComPtr<ID3D11ShaderResourceView> read;
    bool Create(ID3D11Device* device, int w, int h) {
        CD3D11_TEXTURE2D_DESC d(DXGI_FORMAT_R32G32B32A32_FLOAT, w, h, 1, 1,
            D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE);
        ComPtr<ID3D11Texture2D> texture;
        return SUCCEEDED(device->CreateTexture2D(&d, nullptr, &texture)) &&
            SUCCEEDED(device->CreateRenderTargetView(texture.Get(), nullptr, &write)) &&
            SUCCEEDED(device->CreateShaderResourceView(texture.Get(), nullptr, &read));
    }
};

struct SceneFlow {
    ComPtr<ID3D11PixelShader> pack, depth, flow;
    ComPtr<ID3D11Buffer> params;
    FlowImage current[2], prior[2];

    bool Init(ID3D11Device* device, int w, int h) {
        auto compile = [&](const char* entry, ComPtr<ID3D11PixelShader>& target) {
            ComPtr<ID3DBlob> code;
            return SUCCEEDED(D3DCompile(flowShader, sizeof(flowShader)-1, nullptr, nullptr, nullptr,
                entry, "ps_4_0", 0, 0, &code, nullptr)) &&
                SUCCEEDED(device->CreatePixelShader(code->GetBufferPointer(), code->GetBufferSize(), nullptr, &target));
        };
        if (!compile("packEye", pack) || !compile("warpDepth", depth) || !compile("flow", flow)) return false;
        for (int i = 0; i < 2; ++i)
            if (!current[i].Create(device, w, h) || !prior[i].Create(device, w, h)) return false;
        CD3D11_BUFFER_DESC desc(sizeof(FlowParams), D3D11_BIND_CONSTANT_BUFFER);
        return SUCCEEDED(device->CreateBuffer(&desc, nullptr, &params));
    }

    void Commit() { for (int i = 0; i < 2; ++i) std::swap(current[i], prior[i]); }

    bool Draw(ID3D11Device* dev, ID3D11DeviceContext* ctx, Adapter& adapter, ID3D11VertexShader* vs,
              ID3D11RasterizerState* rs, const Capture& frame, ID3D11Texture2D* color, int i,
              const SpaceWarp& warp, const Motion& motion, ID3D11RenderTargetView* mv, ID3D11DepthStencilView* z) {
        const Eye& e = frame.eyes[i];
        const XrPosef delta = motion.discontinuity ? XrPosef{{0,0,0,1},{}} : Difference(warp.eyeWorld[i], motion.eye[i].world);
        FlowParams constants{delta.orientation, delta.position, float(e.reversed),
            e.left,e.up,e.right-e.left,e.down-e.up,float(warp.width),float(warp.height),
            e.nearZ*e.metresPerUnit,e.farZ*e.metresPerUnit};
        ID3D11ShaderResourceView* input[2] = {current[i].read.Get(), prior[i].read.Get()};
        ComPtr<ID3D11ShaderResourceView> rgb, raw;
        ID3D11PixelShader* pass = mv ? flow.Get() : depth.Get();
        if (!mv && !z) {
            D3D11_TEXTURE2D_DESC d{};
            color->GetDesc(&d);
            DXGI_FORMAT format = d.Format;
            if (format == DXGI_FORMAT_R8G8B8A8_TYPELESS) format = DXGI_FORMAT_R8G8B8A8_UNORM;
            if (format == DXGI_FORMAT_B8G8R8A8_TYPELESS) format = DXGI_FORMAT_B8G8R8A8_UNORM;
            if (format == DXGI_FORMAT_R16G16B16A16_TYPELESS) format = DXGI_FORMAT_R16G16B16A16_FLOAT;
            CD3D11_SHADER_RESOURCE_VIEW_DESC sd(D3D11_SRV_DIMENSION_TEXTURE2D, format, 0, 1);
            if (FAILED(dev->CreateShaderResourceView(color, &sd, &rgb)) ||
                !adapter.Read(dev, ctx, e, frame.source[i].Get(), raw)) return false;
            input[0] = rgb.Get(); input[1] = raw.Get();
            mv = current[i].write.Get(); pass = pack.Get();
        }
        D3D11_VIEWPORT vp{0,0,constants.w,constants.h,0,1};
        ctx->RSSetState(rs); ctx->RSSetViewports(1,&vp);
        ctx->OMSetRenderTargets(mv ? 1 : 0, mv ? &mv : nullptr, z);
        ctx->OMSetBlendState(nullptr, nullptr, ~0u);
        ctx->OMSetDepthStencilState(z ? adapter.always.Get() : nullptr, 0);
        ctx->IASetInputLayout(nullptr); ctx->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
        ctx->VSSetShader(vs, nullptr, 0);
        ctx->UpdateSubresource(params.Get(), 0, nullptr, &constants, 0, 0);
        ctx->PSSetConstantBuffers(0, 1, params.GetAddressOf());
        ctx->PSSetShader(pass, nullptr, 0);
        ctx->PSSetShaderResources(0, 2, input);
        ctx->Draw(3,0);
        ID3D11ShaderResourceView* empty[2]{};
        ctx->PSSetShaderResources(0,2,empty);
        ctx->OMSetRenderTargets(0,nullptr,nullptr);
        ctx->OMSetDepthStencilState(nullptr,0);
        return SUCCEEDED(dev->GetDeviceRemovedReason());
    }
};

// The coordinator publishes the identity of the input pair. XR image
// ownership stays on the render thread, within the same begun frame.
struct WarpSubmission {
    SceneFlow gpu;
    ImageChain<true> vectors[2];
    Chain depths[2];
    bool disabled = false, reported = false, captured = false;
    unsigned failures = 0;

    template<class Result, class Retire>
    void Disable(Result& xr, Retire retire) {
        disabled = true;
        captured = false;
        for (int i = 0; i < 2; ++i) {
            if (!xr.restart) xr.Retired("retire motion", vectors[i].Drop(retire));
            if (!xr.restart) xr.Retired("retire warp depth", depths[i].Drop(retire));
        }
        gpu = {};
    }

    template<class Result, class Retire>
    bool Submit(Result& xr, XrSession session, ID3D11Device* dev, ID3D11DeviceContext* ctx, Adapter& adapter,
                ID3D11VertexShader* vs, ID3D11RasterizerState* rs, const Capture& frame, ID3D11Texture2D* const (&colors)[2],
                const Submission& depth, const SpaceWarp& warp, Motion& motion, const uni2vr::Ticket& ticket,
                XrCompositionLayerProjectionView (&views)[2], XrCompositionLayerDepthInfoKHR (&info)[2],
                XrCompositionLayerSpaceWarpInfoFB (&out)[2], Retire retire) {
        if (disabled || xr.restart || !Valid(motion.appSpace) || !(ticket.capabilities & uni2vr::Motion)) return false;
        const int w = warp.width, h = warp.height;
        if (!depth.rgba16 || !w || !h || (!gpu.params && !gpu.Init(dev,w,h))) {
            xr.Issue(depth.rgba16 ? "SpaceWarp GPU setup" : "no RGBA16F motion swapchain", -1);
            Disable(xr,retire);
            return false;
        }
        auto draw = [&](int i, ID3D11RenderTargetView* mv, ID3D11DepthStencilView* z) {
            return gpu.Draw(dev,ctx,adapter,vs,rs,frame,colors[i],i,warp,motion,mv,z);
        };
        // Always seed both histories, including the first frame after a reset.
        if (!draw(0,nullptr,nullptr) || !draw(1,nullptr,nullptr)) {
            xr.Issue("SpaceWarp capture", -1);
            if (++failures >= 3) Disable(xr,retire);
            return false;
        }
        captured = true;
        if (motion.discontinuity || !(ticket.extras[0].valid & ticket.extras[1].valid & uni2vr::Motion)) return false;

        for (int i = 0; i < 2; ++i) {
            auto& d = depths[i]; auto& v = vectors[i];
            if ((!d.handle && !d.Create(xr,session,dev,depth.format,w,h)) ||
                (!v.handle && !v.Create(xr,session,dev,DXGI_FORMAT_R16G16B16A16_FLOAT,w,h))) {
                Disable(xr,retire);
                return false;
            }
            auto write = [&](auto& chain, auto render) {
                return xr.Image(i,chain.handle,chain.images.size(),[&](uint32_t index) {
                    chain.used = true;
                    return render(chain.images[index].Get());
                },[&]{ return chain.Drop(retire); },{1000000,1000000});
            };
            if (!write(d,[&](auto dst){ return draw(i,nullptr,dst); }) ||
                !write(v,[&](auto dst){ return draw(i,dst,nullptr); })) {
                if (++failures >= 3) Disable(xr,retire);
                return false;
            }
            auto& eye = motion.eye[i];
            eye.image = {v.handle,{{0,0},{w,h}},0};
            eye.depth = {d.handle,{{0,0},{w,h}},0};
            eye.releasedNdcXYZ = true;
        }
        failures = 0;
        return warp.Attach(ticket,motion,frame.eyes,views,info,out);
    }

    template<class Result, class Retire>
    void Finish(Result& xr, bool accepted, bool attached, SpaceWarp& warp, const uni2vr::Ticket& ticket,
                const Motion& motion, const Capture& frame, Retire retire) {
        if (attached && !accepted) Disable(xr,retire);
        if (accepted && captured) gpu.Commit();
        warp.Complete(accepted && captured, IdOf(ticket), motion, frame.eyes, ticket.prediction.time);
        captured = false;
    }
};
} // namespace depth
