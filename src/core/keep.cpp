// Option "Fix Clipping Objects". Some games hide what their own flat camera does not see (narrow view, or covered by a hill) by switching the renderers off.
// In the headset that is popping: at the edges, and whenever the head moves. The engine leaves out what an eye cannot see anyway, so these orders are refused.
// Others draw plants and stones directly on the graphics card and leave out there what the flat camera does not see (GPU Instancer): their classes are told the view of the headset.
// Only orders that come from a class for culling: collected things, levels of detail and effects are switched off as the game wants. Nothing is hooked before the option is on.
#include <windows.h>
#include <string.h>
#include <algorithm>
#include <string>
#include <unordered_map>
#include <vector>
#include "../../third_party/minhook/include/MinHook.h"
#define API extern "C" __declspec(dllexport)
void Log(const char* fmt, ...);
typedef void* P; typedef void (*FSet)(P, int); static FSet o_enabled, o_force; static volatile LONG g_keep; static int g_kept;
typedef void (*FMat)(P, float*); static FMat o_proj, o_view; static float g_p[16], g_v[16]; static bool g_haveView, g_toldView; static volatile LONG g_grass; bool CullActive(); bool CullLens(const float*); bool CullPlace(const float*);

// ---- Mono: walks the managed stack ----
typedef int (*FWalk)(P method, int native, int il, int managed, P data); static void (*m_walk)(FWalk, P); static P (*m_class)(P); static P (*m_outer)(P); static const char* (*m_name)(P); static P (*m_image)(P); static const char* (*m_iname)(P);
// 1 hides, 2 wants to know what the camera sees, 4 draws grass (Advanced Terrain Grass)
static std::unordered_map<P, int> g_known; struct Walk { int depth, want; bool found; };
static bool ViewName(const char* n) { std::string s(n ? n : ""); for (auto& c : s) c = (char)tolower((unsigned char)c); return s.find("instancer") != s.npos || s.find("instancing") != s.npos || s.find("indirect") != s.npos || s.find("vegetation") != s.npos; }
static bool CullName(const char* n) { std::string s(n ? n : ""); for (auto& c : s) c = (char)tolower((unsigned char)c); return s.find("culling") != s.npos || s.find("culler") != s.npos || s.find("cullable") != s.npos || s.find("frustum") != s.npos || s.find("occludee") != s.npos; }
static int Culls(P k) {
    auto i = g_known.find(k); if (i != g_known.end()) return i->second; int yes = 0; const char* img = m_image && m_iname ? m_iname(m_image(k)) : "";
    if (!img || (strncmp(img, "UnityEngine", 11) && strncmp(img, "GUVR", 4) && strncmp(img, "mscorlib", 8))) for (P c = k; c && !yes; c = m_outer ? m_outer(c) : nullptr) yes = CullName(m_name(c)) ? 3 : ViewName(m_name(c)) ? 2 : 0;
    if (yes && g_keep) Log("the game hides things by itself: %s", m_name(k)); for (P c = k; c; c = m_outer ? m_outer(c) : nullptr) if (!strcmp(m_name(c), "GrassManager")) yes |= 4; g_known[k] = yes; return yes;
}
static int Step(P method, int, int, int, P data) { Walk* w = (Walk*)data; P k = method ? m_class(method) : nullptr; if (k && (Culls(k) & w->want)) { w->found = true; return 1; } return ++w->depth > 5; }

// ---- IL2CPP: the functions of the classes for culling are known, the return addresses tell who calls ----
static std::vector<ULONG_PTR> g_code, g_look, g_blades; static std::unordered_map<P, int> g_from;
static int FromCode(P ip) {
    auto i = g_from.find(ip); if (i != g_from.end()) return i->second; int yes = 0;
#ifdef _WIN64
    DWORD64 base = 0; PRUNTIME_FUNCTION f = RtlLookupFunctionEntry((DWORD64)ip, &base, nullptr);
    for (int n = 0; f && n < 8; n++) { BYTE* u = (BYTE*)base + f->UnwindData; if (!((u[0] >> 3) & UNW_FLAG_CHAININFO)) break; f = (PRUNTIME_FUNCTION)(u + 4 + ((u[2] + 1) & ~1) * 2); }
    if (f) { ULONG_PTR a = (ULONG_PTR)(base + f->BeginAddress); yes = std::binary_search(g_code.begin(), g_code.end(), a) ? 3 : std::binary_search(g_look.begin(), g_look.end(), a) ? 2 : 0; if (std::binary_search(g_blades.begin(), g_blades.end(), a)) yes |= 4; }
#endif
    g_from[ip] = yes; return yes;
}
static bool ByCulling(int want) {
    if (m_walk) { Walk w = {0, want, false}; m_walk(Step, &w); return w.found; }
    P at[7]; int n = RtlCaptureStackBackTrace(1, 7, at, nullptr); for (int i = 0; i < n; i++) if (FromCode(at[i]) & want) return true; return false;
}
static bool Refuse() { if (!g_keep || !ByCulling(1)) return false; if (!g_kept++) Log("the game's own culling is at work: refused"); return true; }
static void h_enabled(P r, int on) { if (!(on & 255) && Refuse()) return; o_enabled(r, on); }
static void h_force(P r, int off) { if ((off & 255) && Refuse()) return; o_force(r, off); }
static void Told() { if (!g_toldView) { g_toldView = true; Log("the game's culling asks for the camera: it gets the headset view"); } }
static bool ByGrass() { return g_grass && g_haveView && CullActive() && ByCulling(4); }
static void h_proj(P c, float* m) { o_proj(c, m); if (m && ByGrass()) { memcpy(m, g_p, sizeof g_p); return; } if (g_keep && g_haveView && m && CullLens(m) && ByCulling(2)) { Told(); memcpy(m, g_p, sizeof g_p); } }
static void h_view(P c, float* m) { o_view(c, m); if (m && ByGrass()) { memcpy(m, g_v, sizeof g_v); return; } if (g_keep && g_haveView && m && CullPlace(m) && ByCulling(2)) memcpy(m, g_v, sizeof g_v); }
// Grass comes in cells. Which of them are in sight is known from the last flat picture: the grass gets all of them within its distance, the graphics card then sorts out by the view above.
typedef int (*FQuery)(P, int, int, int, P, int); static FQuery o_query; static int h_query(P g, int visible, int distance, int options, P result, int first) { if (!(options & 3) && (visible & 255) && ByGrass()) options |= 1; return o_query(g, visible, distance, options, result, first); }
static bool Put(P f, P h, P* o) { return f && MH_CreateHook(f, h, o) == MH_OK && MH_EnableHook(f) == MH_OK; }
// type, cam: MonoType* of UnityEngine.Renderer and Camera (Mono); code: functions of the classes for culling, look: of those that ask for the view (IL2CPP)
API int guvr_keep_init(P type, P cam, P* code, int n, P* look, int nl) {
    static int done = -1; if (done >= 0) return done; done = 0; g_from.clear(); g_known.clear(); const char *en[] = {"set_enabled", "set_enabled_Injected"}, *fo[] = {"set_forceRenderingOff", "set_forceRenderingOff_Injected"}, *pr[] = {"get_projectionMatrix_Injected", "INTERNAL_get_projectionMatrix"}, *vi[] = {"get_worldToCameraMatrix_Injected", "INTERNAL_get_worldToCameraMatrix"};
    if (HMODULE g = GetModuleHandleW(L"GameAssembly.dll")) {
        if (n + nl <= 0) return 0; for (int i = 0; i < n; i++) g_code.push_back((ULONG_PTR)code[i]); for (int i = 0; i < nl; i++) g_look.push_back((ULONG_PTR)look[i]); std::sort(g_look.begin(), g_look.end()); std::sort(g_code.begin(), g_code.end()); auto ic = (P(*)(const char*))GetProcAddress(g, "il2cpp_resolve_icall"); if (!ic) return 0;
        for (auto s : en) if (!o_enabled) Put(ic((std::string("UnityEngine.Renderer::") + s).c_str()), (P)h_enabled, (P*)&o_enabled);
        for (auto s : fo) if (!o_force) Put(ic((std::string("UnityEngine.Renderer::") + s).c_str()), (P)h_force, (P*)&o_force);
        for (auto s : pr) if (!o_proj) Put(ic((std::string("UnityEngine.Camera::") + s).c_str()), (P)h_proj, (P*)&o_proj);
        for (auto s : vi) if (!o_view) Put(ic((std::string("UnityEngine.Camera::") + s).c_str()), (P)h_view, (P*)&o_view);
    } else {
        HMODULE m = nullptr; for (auto d : {L"mono.dll", L"mono-2.0-bdwgc.dll", L"mono-2.0-sgen.dll", L"mono-2.0-boehm.dll"}) if (!m) m = GetModuleHandleW(d); if (!m || !type) return 0; auto get = [&](const char* s) { return (P)GetProcAddress(m, s); };
        auto cls = (P(*)(P))get("mono_class_from_mono_type"); auto met = (P(*)(P, const char*, int))get("mono_class_get_method_from_name"); auto ic = (P(*)(P))get("mono_lookup_internal_call"); auto walk = (void (*)(FWalk, P))get("mono_stack_walk_no_il"); if (!walk) walk = (void (*)(FWalk, P))get("mono_stack_walk");
        m_class = (P(*)(P))get("mono_method_get_class"); m_name = (const char* (*)(P))get("mono_class_get_name"); m_outer = (P(*)(P))get("mono_class_get_nesting_type"); m_image = (P(*)(P))get("mono_class_get_image"); m_iname = (const char* (*)(P))get("mono_image_get_name"); if (!cls || !met || !ic || !walk || !m_class || !m_name) return 0;
        P k = cls(type); if (!k) return 0; m_walk = walk;
        for (auto s : en) if (!o_enabled) if (P x = met(k, s, strstr(s, "_Inj") ? 2 : 1)) Put(ic(x), (P)h_enabled, (P*)&o_enabled);
        for (auto s : fo) if (!o_force) if (P x = met(k, s, strstr(s, "_Inj") ? 2 : 1)) Put(ic(x), (P)h_force, (P*)&o_force);
        auto any = [&](P c, const char* s) { P x = nullptr; for (int a = 1; a < 3 && !x; a++) x = met(c, s, a); return x ? ic(x) : nullptr; };
        if (P c = cam ? cls(cam) : nullptr) { for (auto s : pr) if (!o_proj) Put(any(c, s), (P)h_proj, (P*)&o_proj); for (auto s : vi) if (!o_view) Put(any(c, s), (P)h_view, (P*)&o_view); }
    }
    done = (o_enabled ? 1 : 0) | (o_force ? 2 : 0) | (o_proj ? 4 : 0) | (o_view ? 8 : 0); return done;
}
// type: MonoType* of Camera and CullingGroup (Mono); code: functions of the grass (IL2CPP). 7: all found
API int guvr_grass_init(P cam, P group, P* code, int n) {
    static int done = -1; if (done >= 0) return done; done = 0; MH_Initialize(); const char *pr[] = {"get_projectionMatrix_Injected", "INTERNAL_get_projectionMatrix"}, *vi[] = {"get_worldToCameraMatrix_Injected", "INTERNAL_get_worldToCameraMatrix"};
    if (HMODULE g = GetModuleHandleW(L"GameAssembly.dll")) {
        auto ic = (P(*)(const char*))GetProcAddress(g, "il2cpp_resolve_icall"); if (n <= 0 || !ic) return 0; for (int i = 0; i < n; i++) g_blades.push_back((ULONG_PTR)code[i]); std::sort(g_blades.begin(), g_blades.end()); g_from.clear();
        for (auto s : pr) if (!o_proj) Put(ic((std::string("UnityEngine.Camera::") + s).c_str()), (P)h_proj, (P*)&o_proj); for (auto s : vi) if (!o_view) Put(ic((std::string("UnityEngine.Camera::") + s).c_str()), (P)h_view, (P*)&o_view); Put(ic("UnityEngine.CullingGroup::QueryIndices"), (P)h_query, (P*)&o_query);
    } else {
        HMODULE m = nullptr; for (auto d : {L"mono.dll", L"mono-2.0-bdwgc.dll", L"mono-2.0-sgen.dll", L"mono-2.0-boehm.dll"}) if (!m) m = GetModuleHandleW(d); if (!m || !cam || !group) return 0; auto get = [&](const char* s) { return (P)GetProcAddress(m, s); };
        auto cls = (P(*)(P))get("mono_class_from_mono_type"); auto met = (P(*)(P, const char*, int))get("mono_class_get_method_from_name"); auto ic = (P(*)(P))get("mono_lookup_internal_call"); auto walk = (void (*)(FWalk, P))get("mono_stack_walk_no_il"); if (!walk) walk = (void (*)(FWalk, P))get("mono_stack_walk");
        m_class = (P(*)(P))get("mono_method_get_class"); m_name = (const char* (*)(P))get("mono_class_get_name"); m_outer = (P(*)(P))get("mono_class_get_nesting_type"); m_image = (P(*)(P))get("mono_class_get_image"); m_iname = (const char* (*)(P))get("mono_image_get_name"); if (!cls || !met || !ic || !walk || !m_class || !m_name) return 0;
        P c = cls(cam), q = cls(group); if (!c || !q) return 0; m_walk = walk; g_known.clear(); auto any = [&](P k, const char* s) { P x = nullptr; for (int a = 1; a < 3 && !x; a++) x = met(k, s, a); return x ? ic(x) : nullptr; };
        for (auto s : pr) if (!o_proj) Put(any(c, s), (P)h_proj, (P*)&o_proj); for (auto s : vi) if (!o_view) Put(any(c, s), (P)h_view, (P*)&o_view); if (P x = met(q, "QueryIndices", 5)) Put(ic(x), (P)h_query, (P*)&o_query);
    }
    done = (o_proj ? 1 : 0) | (o_view ? 2 : 0) | (o_query ? 4 : 0); if ((done & 3) == 3) InterlockedExchange(&g_grass, 1); return done;
}
// what the headset sees, a little wider, for one frame
API void guvr_keep_view(const float* proj, const float* view) { memcpy(g_p, proj, sizeof g_p); memcpy(g_v, view, sizeof g_v); g_haveView = true; }
API void guvr_keep(int on) { InterlockedExchange(&g_keep, on); }
