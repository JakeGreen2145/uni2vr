// Option "Fix Clipping Objects". Some games hide what their own flat camera does not see (narrow view, or covered by a hill) by switching the renderers off.
// In the headset that is popping: at the edges, and whenever the head moves. The engine leaves out what an eye cannot see anyway, so these orders are refused.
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

// ---- Mono: walks the managed stack ----
typedef int (*FWalk)(P method, int native, int il, int managed, P data); static void (*m_walk)(FWalk, P); static P (*m_class)(P); static P (*m_outer)(P); static const char* (*m_name)(P); static P (*m_image)(P); static const char* (*m_iname)(P);
static std::unordered_map<P, bool> g_known; struct Walk { int depth; bool found; };
static bool CullName(const char* n) { std::string s(n ? n : ""); for (auto& c : s) c = (char)tolower((unsigned char)c); return s.find("culling") != s.npos || s.find("culler") != s.npos || s.find("cullable") != s.npos || s.find("frustum") != s.npos || s.find("occludee") != s.npos; }
static bool Culls(P k) {
    auto i = g_known.find(k); if (i != g_known.end()) return i->second; bool yes = false; const char* img = m_image && m_iname ? m_iname(m_image(k)) : "";
    if (!img || (strncmp(img, "UnityEngine", 11) && strncmp(img, "GUVR", 4) && strncmp(img, "mscorlib", 8))) for (P c = k; c && !yes; c = m_outer ? m_outer(c) : nullptr) yes = CullName(m_name(c));
    if (yes) Log("the game hides things by itself (%s): they stay visible", m_name(k)); g_known[k] = yes; return yes;
}
static int Step(P method, int, int, int, P data) { Walk* w = (Walk*)data; P k = method ? m_class(method) : nullptr; if (k && Culls(k)) { w->found = true; return 1; } return ++w->depth > 5; }

// ---- IL2CPP: the functions of the classes for culling are known, the return addresses tell who calls ----
static std::vector<ULONG_PTR> g_code; static std::unordered_map<P, bool> g_from;
static bool FromCode(P ip) {
    auto i = g_from.find(ip); if (i != g_from.end()) return i->second; bool yes = false;
#ifdef _WIN64
    DWORD64 base = 0; PRUNTIME_FUNCTION f = RtlLookupFunctionEntry((DWORD64)ip, &base, nullptr);
    for (int n = 0; f && n < 8; n++) { BYTE* u = (BYTE*)base + f->UnwindData; if (!((u[0] >> 3) & UNW_FLAG_CHAININFO)) break; f = (PRUNTIME_FUNCTION)(u + 4 + ((u[2] + 1) & ~1) * 2); }
    if (f) yes = std::binary_search(g_code.begin(), g_code.end(), (ULONG_PTR)(base + f->BeginAddress));
#endif
    g_from[ip] = yes; return yes;
}
static bool ByCulling() {
    if (m_walk) { Walk w = {0, false}; m_walk(Step, &w); return w.found; }
    P at[7]; int n = RtlCaptureStackBackTrace(1, 7, at, nullptr); for (int i = 0; i < n; i++) if (FromCode(at[i])) return true; return false;
}
static bool Refuse() { if (!g_keep || !ByCulling()) return false; if (!g_kept++) Log("the game's own culling is at work: refused"); return true; }
static void h_enabled(P r, int on) { if (!(on & 255) && Refuse()) return; o_enabled(r, on); }
static void h_force(P r, int off) { if ((off & 255) && Refuse()) return; o_force(r, off); }
static bool Put(P f, P h, P* o) { return f && MH_CreateHook(f, h, o) == MH_OK && MH_EnableHook(f) == MH_OK; }
// type: MonoType* of UnityEngine.Renderer (Mono); code: functions of the classes for culling (IL2CPP)
API int guvr_keep_init(P type, P* code, int n) {
    static int done = -1; if (done >= 0) return done; done = 0; const char *en[] = {"set_enabled", "set_enabled_Injected"}, *fo[] = {"set_forceRenderingOff", "set_forceRenderingOff_Injected"};
    if (HMODULE g = GetModuleHandleW(L"GameAssembly.dll")) {
        if (n <= 0) return 0; for (int i = 0; i < n; i++) g_code.push_back((ULONG_PTR)code[i]); std::sort(g_code.begin(), g_code.end()); auto ic = (P(*)(const char*))GetProcAddress(g, "il2cpp_resolve_icall"); if (!ic) return 0;
        for (auto s : en) if (!o_enabled) Put(ic((std::string("UnityEngine.Renderer::") + s).c_str()), (P)h_enabled, (P*)&o_enabled);
        for (auto s : fo) if (!o_force) Put(ic((std::string("UnityEngine.Renderer::") + s).c_str()), (P)h_force, (P*)&o_force);
    } else {
        HMODULE m = nullptr; for (auto d : {L"mono.dll", L"mono-2.0-bdwgc.dll", L"mono-2.0-sgen.dll", L"mono-2.0-boehm.dll"}) if (!m) m = GetModuleHandleW(d); if (!m || !type) return 0; auto get = [&](const char* s) { return (P)GetProcAddress(m, s); };
        auto cls = (P(*)(P))get("mono_class_from_mono_type"); auto met = (P(*)(P, const char*, int))get("mono_class_get_method_from_name"); auto ic = (P(*)(P))get("mono_lookup_internal_call"); auto walk = (void (*)(FWalk, P))get("mono_stack_walk_no_il"); if (!walk) walk = (void (*)(FWalk, P))get("mono_stack_walk");
        m_class = (P(*)(P))get("mono_method_get_class"); m_name = (const char* (*)(P))get("mono_class_get_name"); m_outer = (P(*)(P))get("mono_class_get_nesting_type"); m_image = (P(*)(P))get("mono_class_get_image"); m_iname = (const char* (*)(P))get("mono_image_get_name"); if (!cls || !met || !ic || !walk || !m_class || !m_name) return 0;
        P k = cls(type); if (!k) return 0; m_walk = walk;
        for (auto s : en) if (!o_enabled) if (P x = met(k, s, strstr(s, "_Inj") ? 2 : 1)) Put(ic(x), (P)h_enabled, (P*)&o_enabled);
        for (auto s : fo) if (!o_force) if (P x = met(k, s, strstr(s, "_Inj") ? 2 : 1)) Put(ic(x), (P)h_force, (P*)&o_force);
    }
    done = (o_enabled ? 1 : 0) | (o_force ? 2 : 0); return done;
}
API void guvr_keep(int on) { InterlockedExchange(&g_keep, on); }
