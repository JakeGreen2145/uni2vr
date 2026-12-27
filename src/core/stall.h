// What a game that stands still is waiting for: the modules on the stack of its threads, and the names of the game's own methods on its main thread (Mono).
// Threads are stopped only while their stack is copied; nothing of the game is changed. Needs Log, g_mainId, g_rendId.
#include <tlhelp32.h>
static ULONG_PTR g_stack[2049];
static size_t Grab(DWORD id) {
    HANDLE t = id ? OpenThread(THREAD_SUSPEND_RESUME | THREAD_GET_CONTEXT, FALSE, id) : nullptr; if (!t) return 0; size_t k = 0;
    if (SuspendThread(t) != (DWORD)-1) {   // nothing but copying until it runs again: it may hold any lock
        CONTEXT c = {}; c.ContextFlags = CONTEXT_CONTROL;
        if (GetThreadContext(t, &c)) {
#ifdef _WIN64
            ULONG_PTR ip = c.Rip, sp = c.Rsp;
#else
            ULONG_PTR ip = c.Eip, sp = c.Esp;
#endif
            g_stack[k++] = ip; MEMORY_BASIC_INFORMATION m; if (VirtualQuery((void*)sp, &m, sizeof m) && m.State == MEM_COMMIT) { size_t w = min((size_t)2048, (size_t)((ULONG_PTR)m.BaseAddress + m.RegionSize - sp) / sizeof(ULONG_PTR)); memcpy(g_stack + 1, (void*)sp, w * sizeof(ULONG_PTR)); k += w; }
        }
        ResumeThread(t);
    }
    CloseHandle(t); return k;
}
static void StackOf(DWORD id, char* to, size_t n, int most = 14) {
    *to = 0; size_t k = Grab(id); HMODULE last = nullptr; int said = 0;
    for (size_t i = 0; i < k && said < most; i++) {
        MEMORY_BASIC_INFORMATION m; if (g_stack[i] < 65536 || !VirtualQuery((void*)g_stack[i], &m, sizeof m) || m.Type != MEM_IMAGE || !(m.Protect & 0xF0)) continue; HMODULE h = (HMODULE)m.AllocationBase; if (h == last) continue; last = h;
        char p[MAX_PATH]; if (!GetModuleFileNameA(h, p, MAX_PATH)) continue; const char* b = strrchr(p, '\\'); char one[96]; sprintf_s(one, "%s%.60s+%llx", said ? " < " : "", b ? b + 1 : p, (unsigned long long)(g_stack[i] - (ULONG_PTR)h)); strcat_s(to, n, one); said++;
    }
}
// ---- names of compiled methods ----
static void* g_monoDomain; static void* (__cdecl *m_find)(void*, void*); static void* (__cdecl *m_method)(void*); static char* (__cdecl *m_name)(void*, int);
static void StallInit() {   // on the main thread, which knows the domain of the game's scripts
    HMODULE h = GetModuleHandleA("mono.dll"); if (!h) return;   /* the newer Mono complains about every question from a thread it does not know */
    auto dom = (void* (__cdecl*)())GetProcAddress(h, "mono_domain_get"); (FARPROC&)m_find = GetProcAddress(h, "mono_jit_info_table_find"); (FARPROC&)m_method = GetProcAddress(h, "mono_jit_info_get_method"); (FARPROC&)m_name = GetProcAddress(h, "mono_method_full_name");
    if (dom && m_find && m_method && m_name) g_monoDomain = dom();
}
static bool NameOf(ULONG_PTR ip, char* to, size_t n) {
    __try { void* j = m_find(g_monoDomain, (void*)ip); void* m = j ? m_method(j) : nullptr; char* s = m ? m_name(m, 0) : nullptr; if (!s) return false; strncpy_s(to, n, s, _TRUNCATE); return true; /* its few bytes stay: freeing needs the allocator of that Mono */ }
    __except (EXCEPTION_EXECUTE_HANDLER) { return false; }
}
static void NamesOf(DWORD id, char* to, size_t n) {
    *to = 0; if (!g_monoDomain) return; size_t k = Grab(id); char last[160] = ""; int said = 0, asked = 0;
    for (size_t i = 0; i < k && said < 12 && asked < 200; i++) {
        MEMORY_BASIC_INFORMATION m; if (g_stack[i] < 65536 || !VirtualQuery((void*)g_stack[i], &m, sizeof m) || m.State != MEM_COMMIT || m.Type != MEM_PRIVATE || !(m.Protect & 0xF0)) continue;
        char one[160]; asked++; if (!NameOf(g_stack[i], one, sizeof one) || !strcmp(one, last)) continue; strcpy_s(last, one); if (strlen(to) + strlen(one) + 5 > n) break; if (said++) strcat_s(to, n, " < "); strcat_s(to, n, one);
    }
}
static void StallDetails() {
    static char s[2000]; NamesOf(g_mainId, s, sizeof s); if (*s) Log("  methods of the game: %s", s);
    static char seen[14][600]; int n = 0, count[14] = {}, all = 0; HANDLE h = CreateToolhelp32Snapshot(TH32CS_SNAPTHREAD, 0); if (h == INVALID_HANDLE_VALUE) return; THREADENTRY32 t = {sizeof t}; DWORD own = GetCurrentProcessId(), me = GetCurrentThreadId();
    for (BOOL ok = Thread32First(h, &t); ok; ok = Thread32Next(h, &t)) {   // the other threads, equal ones once
        if (t.th32OwnerProcessID != own || t.th32ThreadID == me || t.th32ThreadID == g_mainId || t.th32ThreadID == g_rendId) continue; all++; char one[600]; StackOf(t.th32ThreadID, one, sizeof one, 5); int i = 0; while (i < n && strcmp(seen[i], one)) i++; if (i == n) { if (n == 14) continue; strcpy_s(seen[n++], one); } count[i]++;
    }
    CloseHandle(h); Log("  %d other threads:", all); for (int i = 0; i < n; i++) Log("    %d x %s", count[i], seen[i]);
}
