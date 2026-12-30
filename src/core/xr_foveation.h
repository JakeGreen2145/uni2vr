#pragma once
#include <cstring>
#include <openxr/openxr.h>
#include "foveation.h"

// Optional inputs on the existing instance, session and controller action set.
// The frame owns the normalized values. Meshes remain borrowed until the
// render completion event, before the next prediction can change them.
namespace foveation {
struct VisibilityCache {
    Mask mesh;
    std::vector<XrVector2f> points;
    Frustum real{}, drawn{};
    bool queried = false;
    uint64_t serial = 0;
    void Invalidate() { queried = false; mesh.revision = 0; }

    void Read(PFN_xrGetVisibilityMaskKHR get, XrSession session, const uni2vr::Identity& id, uint32_t index,
              const uni2vr::View& view, uni2vr::EyeExtras& eye) {
        const Frustum visible = Tangents(view.realFov), projection = Tangents(view.fov);
        eye.valid &= ~Visibility;
        eye.visibility = {};
        if (!get || !visible.Valid() || !projection.Valid()) return;
        if (!queried || !(real == visible) || !(drawn == projection)) {
            Invalidate();
            real = visible;
            drawn = projection;
            queried = true;
            XrVisibilityMaskKHR mask{XR_TYPE_VISIBILITY_MASK_KHR};
            auto fetch = [&] { return get(session, XR_VIEW_CONFIGURATION_TYPE_PRIMARY_STEREO,
                index, XR_VISIBILITY_MASK_TYPE_HIDDEN_TRIANGLE_MESH_KHR, &mask) == XR_SUCCESS; };
            if (!fetch() || mask.vertexCountOutput < 3 || mask.vertexCountOutput > 16384 ||
                !mask.indexCountOutput || mask.indexCountOutput > 49152 || mask.indexCountOutput % 3) return;
            mask.vertexCapacityInput = mask.vertexCountOutput;
            mask.indexCapacityInput = mask.indexCountOutput;
            points.resize(mask.vertexCapacityInput);
            mesh.indices.resize(mask.indexCapacityInput);
            mask.vertices = points.data();
            mask.indices = mesh.indices.data();
            if (!fetch() || mask.vertexCountOutput != mask.vertexCapacityInput ||
                mask.indexCountOutput != mask.indexCapacityInput) return;
            mesh.vertices.resize(points.size());
            for (size_t i = 0; i < points.size(); ++i) mesh.vertices[i] = {points[i].x, points[i].y};
            if (mesh.Valid()) mesh.revision = (++serial << 1) | index;
        }
        if (!mesh.revision) return;
        eye.visibility = {id, index, view.fov, view.image, mesh.revision};
        eye.valid |= Visibility;
    }
};

struct OpenXRFoveation {
    uint32_t enabled = 0;
    XrAction action = XR_NULL_HANDLE;
    XrSpace space = XR_NULL_HANDLE;
    PFN_xrGetVisibilityMaskKHR getMask = nullptr;
    VisibilityCache masks[2];

    uint32_t Capabilities() const {
        return (space ? Gaze : 0u) | (getMask ? Visibility : 0u);
    }
    void Extensions(uint32_t requested, const std::vector<XrExtensionProperties>& available,
                    const char** names, uint32_t& count) {
        enabled = 0;
        for (const auto& e : available) {
            if ((requested & Gaze) && !strcmp(e.extensionName, XR_EXT_EYE_GAZE_INTERACTION_EXTENSION_NAME))
                enabled |= Gaze;
            if ((requested & Visibility) && !strcmp(e.extensionName, XR_KHR_VISIBILITY_MASK_EXTENSION_NAME))
                enabled |= Visibility;
        }
        if (enabled & Gaze) names[count++] = XR_EXT_EYE_GAZE_INTERACTION_EXTENSION_NAME;
        if (enabled & Visibility) names[count++] = XR_KHR_VISIBILITY_MASK_EXTENSION_NAME;
    }

    void ResetMasks() { for (auto& mask : masks) mask.Invalidate(); }
    void Changed(XrSession session, const XrEventDataVisibilityMaskChangedKHR& e) {
        if (e.session == session && e.viewConfigurationType == XR_VIEW_CONFIGURATION_TYPE_PRIMARY_STEREO &&
            e.viewIndex < 2) masks[e.viewIndex].Invalidate();
    }
    void Drop() {
        if (space) xrDestroySpace(space);
        space = XR_NULL_HANDLE;
        action = XR_NULL_HANDLE; // destroyed with the set and instance
        getMask = nullptr;
        enabled = 0;
        ResetMasks();
    }

    void InitMasks(XrInstance instance) {
        PFN_xrVoidFunction fn = nullptr;
        if ((enabled & Visibility) && xrGetInstanceProcAddr(instance, "xrGetVisibilityMaskKHR", &fn) == XR_SUCCESS)
            getMask = reinterpret_cast<PFN_xrGetVisibilityMaskKHR>(fn);
    }
    void Bind(XrInstance instance, XrSystemId system, XrActionSet set) {
        if (!(enabled & Gaze)) return;
        XrSystemEyeGazeInteractionPropertiesEXT gaze{XR_TYPE_SYSTEM_EYE_GAZE_INTERACTION_PROPERTIES_EXT};
        XrSystemProperties properties{XR_TYPE_SYSTEM_PROPERTIES, &gaze};
        if (xrGetSystemProperties(instance, system, &properties) != XR_SUCCESS || !gaze.supportsEyeGazeInteraction) return;
        XrInteractionProfileSuggestedBinding profile{XR_TYPE_INTERACTION_PROFILE_SUGGESTED_BINDING};
        XrActionSuggestedBinding binding{};
        if (xrStringToPath(instance, "/interaction_profiles/ext/eye_gaze_interaction", &profile.interactionProfile) != XR_SUCCESS ||
            xrStringToPath(instance, "/user/eyes_ext/input/gaze_ext/pose", &binding.binding) != XR_SUCCESS) return;
        XrActionCreateInfo create{XR_TYPE_ACTION_CREATE_INFO};
        create.actionType = XR_ACTION_TYPE_POSE_INPUT;
        strcpy_s(create.actionName, "eye_gaze");
        strcpy_s(create.localizedActionName, "Foveated rendering");
        if (xrCreateAction(set, &create, &binding.action) != XR_SUCCESS) return;
        profile.countSuggestedBindings = 1;
        profile.suggestedBindings = &binding;
        if (xrSuggestInteractionProfileBindings(instance, &profile) == XR_SUCCESS) action = binding.action;
    }
    void Attached(XrSession session) {
        if (!action) return;
        XrActionSpaceCreateInfo create{XR_TYPE_ACTION_SPACE_CREATE_INFO};
        create.action = action;
        create.poseInActionSpace.orientation.w = 1;
        XrSpace result = XR_NULL_HANDLE;
        if (xrCreateActionSpace(session, &create, &result) == XR_SUCCESS) space = result;
    }

    // Only called after the existing focused, successful action sync.
    void Locate(XrSession session, XrSpace base, const uni2vr::Prediction& p, uni2vr::EyeExtras (&eyes)[2]) const {
        for (auto& e : eyes) {
            e.valid &= ~Gaze;
            e.u = e.v = 0;
            e.sampleTime = e.maxAge = 0;
        }
        if (!space || !base || !p.render || !p.focused || !p.tracked) return;
        XrActionStateGetInfo info{XR_TYPE_ACTION_STATE_GET_INFO};
        info.action = action;
        XrActionStatePose state{XR_TYPE_ACTION_STATE_POSE};
        if (xrGetActionStatePose(session, &info, &state) != XR_SUCCESS || !state.isActive) return;
        XrEyeGazeSampleTimeEXT sample{XR_TYPE_EYE_GAZE_SAMPLE_TIME_EXT};
        XrSpaceLocation location{XR_TYPE_SPACE_LOCATION, &sample};
        constexpr XrSpaceLocationFlags need = XR_SPACE_LOCATION_ORIENTATION_VALID_BIT |
            XR_SPACE_LOCATION_ORIENTATION_TRACKED_BIT | XR_SPACE_LOCATION_POSITION_VALID_BIT |
            XR_SPACE_LOCATION_POSITION_TRACKED_BIT;
        if (xrLocateSpace(space, base, p.time, &location) != XR_SUCCESS || (location.locationFlags & need) != need) return;
        const auto& q = location.pose.orientation;
        for (int i = 0; i < 2; ++i)
            Project(eyes[i], p.eye[i], {q.x, q.y, q.z, q.w}, sample.time);
    }
};
} // namespace foveation
