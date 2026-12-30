// Script the production helper's OpenXR calls. No loader, headset or graphics device.
#include "../../src/core/frame.h"
#include <stdio.h>
#include <stdlib.h>
#include <string>

#define CHECK(x) do { if (!(x)) { fprintf(stderr, "line %d: %s\n", __LINE__, #x); exit(1); } } while (0)
struct Script {
    XrResult begin = XR_SUCCESS, acquire = XR_SUCCESS, wait = XR_SUCCESS, retry = XR_SUCCESS;
    XrResult release = XR_SUCCESS, destroy = XR_SUCCESS, end = XR_SUCCESS;
    bool write = true;
    uint32_t index = 1, layers = 0;
    XrSwapchain chain = XR_NULL_HANDLE;
    std::string calls;
} script;

XRAPI_ATTR XrResult XRAPI_CALL xrBeginFrame(XrSession, const XrFrameBeginInfo*) {
    script.calls += 'B'; return script.begin;
}
XRAPI_ATTR XrResult XRAPI_CALL xrAcquireSwapchainImage(XrSwapchain chain, const XrSwapchainImageAcquireInfo*, uint32_t* ix) {
    script.calls += 'A'; script.chain = chain; *ix = script.index; return script.acquire;
}
XRAPI_ATTR XrResult XRAPI_CALL xrWaitSwapchainImage(XrSwapchain chain, const XrSwapchainImageWaitInfo* wi) {
    CHECK(chain == script.chain && wi->timeout > 0 && wi->timeout < XR_INFINITE_DURATION);
    bool retry = script.calls.back() == 'W'; script.calls += 'W'; return retry ? script.retry : script.wait;
}
XRAPI_ATTR XrResult XRAPI_CALL xrReleaseSwapchainImage(XrSwapchain chain, const XrSwapchainImageReleaseInfo*) {
    CHECK(chain == script.chain); script.calls += 'R'; return script.release;
}
XRAPI_ATTR XrResult XRAPI_CALL xrEndFrame(XrSession, const XrFrameEndInfo* info) {
    script.calls += 'E'; script.layers = info->layerCount; return script.end;
}

static FrameResult Start(XrResult begin = XR_SUCCESS) {
    script = Script(); script.begin = begin; FrameResult f;
    CHECK(f.Begin(XR_NULL_HANDLE) == XR_SUCCEEDED(begin)); return f;
}
static bool Picture(FrameResult& f, int target) {
    XrSwapchain sc = (XrSwapchain)(uintptr_t)(target + 1);
    bool ok = f.Image(target, sc, 2,
        [](uint32_t ix) { CHECK(ix == script.index); script.calls += 'D'; return script.write; },
        [] { script.calls += 'X'; return script.destroy; });
    if (target < 4) f.ready[target] = ok;
    return ok;
}
static bool Finish(FrameResult& f) {
    XrFrameEndInfo info{XR_TYPE_FRAME_END_INFO};
    XrCompositionLayerProjection eyes{XR_TYPE_COMPOSITION_LAYER_PROJECTION}; eyes.viewCount = 2;
    XrCompositionLayerQuad quad{XR_TYPE_COMPOSITION_LAYER_QUAD};
    const XrCompositionLayerBaseHeader* layers[3] = {}; info.layers = layers;
    if (f.Eyes()) layers[info.layerCount++] = (const XrCompositionLayerBaseHeader*)&eyes;
    for (int i = 2; i < 4; i++) if (f.ready[i]) layers[info.layerCount++] = (const XrCompositionLayerBaseHeader*)&quad;
    return f.End(XR_NULL_HANDLE, info);
}
static void Ownership() {
    std::atomic<int> open{2};
    CHECK(!ClaimFrame(open, 1) && ClaimFrame(open, 2) && !ClaimFrame(open, 2) && !ClaimFrame(open, -1));
    auto f = Start(XR_ERROR_RUNTIME_FAILURE);
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "B" && f.restart);
    f = Start(XR_FRAME_DISCARDED);
    CHECK(Picture(f, 0) && Picture(f, 1) && Finish(f) && !Finish(f) && script.calls == "BAWDRAWDRE");
    f = Start(); script.wait = XR_TIMEOUT_EXPIRED;
    CHECK(XR_SUCCEEDED(script.wait) && !Picture(f, 0) && !Finish(f));
    CHECK(script.calls == "BAWWRE" && f.first.result == XR_TIMEOUT_EXPIRED && !f.restart);
    f = Start(); script.wait = script.retry = XR_TIMEOUT_EXPIRED;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BAWWXE");
    f = Start(); script.wait = XR_ERROR_RUNTIME_FAILURE;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BAWXE");
    f = Start(); script.release = XR_ERROR_RUNTIME_FAILURE;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BAWDRXE");
    f = Start(); script.wait = XR_TIMEOUT_EXPIRED; script.release = XR_ERROR_RUNTIME_FAILURE;
    CHECK(!Picture(f, 0) && script.calls == "BAWWRX" && f.first.result == XR_TIMEOUT_EXPIRED && f.last.result == script.release);
    f = Start(); script.write = false;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BAWDRE");
    f = Start();
    CHECK(!f.Image(0, XR_NULL_HANDLE, 2, [](uint32_t) -> bool { throw 1; }, [] { return XR_SUCCESS; }));
    CHECK(!Finish(f) && f.restart && script.calls == "BAWRE" && !script.layers);
    f = Start(); script.index = 2;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BAWRE");
}
static void Loss() {
    auto f = Start(XR_SESSION_LOSS_PENDING);
    CHECK(!Picture(f, 0) && !Finish(f) && f.restart && script.calls == "BE");
    f = Start(); script.wait = XR_TIMEOUT_EXPIRED; script.retry = XR_ERROR_INSTANCE_LOST;
    CHECK(!Picture(f, 0) && !Picture(f, 2) && !Finish(f) && script.calls == "BAWW");
    CHECK(f.first.result == XR_TIMEOUT_EXPIRED && f.last.result == XR_ERROR_INSTANCE_LOST && f.restart);
    f = Start(); script.acquire = XR_ERROR_SESSION_LOST;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BA" && f.restart);
    f = Start(); script.release = XR_ERROR_RUNTIME_FAILURE; script.destroy = XR_ERROR_SESSION_LOST;
    CHECK(!Picture(f, 0) && !Finish(f) && script.calls == "BAWDRX" && f.restart);
    f = Start(); CHECK(Picture(f, 0) && Picture(f, 1)); script.release = XR_SESSION_LOSS_PENDING;
    CHECK(!Picture(f, 3) && !Finish(f) && !script.layers && f.restart);
    f = Start(); script.wait = XR_TIMEOUT_EXPIRED; script.retry = XR_SESSION_LOSS_PENDING; script.end = XR_ERROR_RUNTIME_FAILURE;
    CHECK(!Picture(f, 0) && !Finish(f) && f.first.result == XR_TIMEOUT_EXPIRED && f.loss.result == XR_SESSION_LOSS_PENDING);
    f = Start(); CHECK(Picture(f, 0) && Picture(f, 1)); script.end = XR_SESSION_LOSS_PENDING;
    CHECK(!Finish(f) && f.restart);
}
static void Counts() {
    auto invalid = Start(); CHECK(Picture(invalid, 0) && Picture(invalid, 1));
    XrCompositionLayerProjection mono{XR_TYPE_COMPOSITION_LAYER_PROJECTION}; mono.viewCount = 1;
    const auto* layer = (const XrCompositionLayerBaseHeader*)&mono;
    XrFrameEndInfo info{XR_TYPE_FRAME_END_INFO}; info.layers = &layer; info.layerCount = 1;
    CHECK(!invalid.End(XR_NULL_HANDLE, info));
    FrameCounts counts;
    auto f = Start(); counts.Add(f, false, Finish(f)); CHECK(script.calls == "BE" && !script.layers);
    f = Start(); CHECK(Picture(f, 2)); counts.Add(f, false, Finish(f)); CHECK(script.layers == 1);
    f = Start(); CHECK(Picture(f, 0)); script.release = XR_ERROR_RUNTIME_FAILURE;
    CHECK(!Picture(f, 1)); counts.Add(f, false, Finish(f)); CHECK(!script.layers);
    f = Start(); CHECK(Picture(f, 0) && Picture(f, 1)); script.end = XR_ERROR_RUNTIME_FAILURE;
    counts.Add(f, false, Finish(f));
    counts.Add(FrameResult(), true, true);
    CHECK(!counts.stereo && counts.simulated == 1 && counts.skipped == 4 && counts.failures == 2);
    for (int i = 2; i <= 4; i++) {
        f = Start(); CHECK(Picture(f, 0) && Picture(f, 1)); script.acquire = XR_ERROR_RUNTIME_FAILURE;
        CHECK(!Picture(f, i) && f.Eyes()); counts.Add(f, false, Finish(f)); CHECK(script.layers == 1);
    }
    f = Start(); CHECK(Picture(f, 0) && Picture(f, 1)); script.wait = XR_TIMEOUT_EXPIRED;
    CHECK(!Picture(f, 3)); counts.Add(f, false, Finish(f));
    CHECK(counts.stereo == 4 && counts.failures == 6 && counts.error.result == XR_TIMEOUT_EXPIRED);
}
static void ViewsAndResize() {
    XrView v[2] = {}, cache[2] = {}; bool positions = false; FrameResult f;
    auto orientation = XR_VIEW_STATE_ORIENTATION_VALID_BIT, both = orientation | XR_VIEW_STATE_POSITION_VALID_BIT;
    CHECK(!f.Views(XR_SUCCESS, 2, orientation, v, cache, positions));
    v[0].pose.position.x = -.03f; v[1].pose.position.x = .03f;
    CHECK(f.Views(XR_SUCCESS, 2, both, v, cache, positions));
    v[0].pose.position.x = v[1].pose.position.x = 0;
    for (unsigned n : {0u, 1u, 3u}) CHECK(!f.Views(XR_SUCCESS, n, both, v, cache, positions));
    CHECK(!f.Views(XR_ERROR_RUNTIME_FAILURE, 2, both, v, cache, positions));
    CHECK(!f.Views(XR_SUCCESS, 2, XR_VIEW_STATE_POSITION_VALID_BIT, v, cache, positions));
    v[1].pose.orientation.y = .5f;
    CHECK(f.Views(XR_SUCCESS, 2, orientation, v, cache, positions));
    CHECK(cache[0].pose.position.x == -.03f && cache[1].pose.position.x == .03f && cache[1].pose.orientation.y == .5f);

    int eyes[] = {1, 2}, next = 2, dropped = 0;
    auto make = [&](int& t) { t = ++next; return t != 4; };
    auto drop = [&](int t) { dropped = dropped * 10 + t; };
    CHECK(!ResizeEyes(eyes, make, drop) && eyes[0] == 1 && eyes[1] == 2 && dropped == 34);
    CHECK(ResizeEyes(eyes, make, drop) && eyes[0] == 5 && eyes[1] == 6 && dropped == 3412);
}
int main() {
    Ownership(); Loss(); Counts(); ViewsAndResize();
    puts("OpenXR frame checks passed"); return 0;
}
