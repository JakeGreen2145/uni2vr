// The Mono of Unity 4 (mono.dll, 64 bit; the one of Unity 5 does not need this) connects its compiled methods with jumps that reach 2 GB, and takes for granted that Windows hands out memory from the bottom.
// Once the game and the pictures for the headset have filled the lower 2 GB, new code lands above and such a jump goes exactly 4 GB past its target: crash (0xC0000005 at 0x1_xxxx0000).
// So a piece of the lower 2 GB is kept free for code. It is only touched when Windows would put code above; games that load high on purpose are left alone.
#pragma once
#include <windows.h>
#include <string.h>
#ifdef _WIN64
namespace lowcode {
typedef LPVOID(WINAPI* FAlloc)(LPVOID, SIZE_T, DWORD, DWORD);
static const SIZE_T STEP = 0x10000; static const int COUNT = 1024;   // 64 MB in pieces of 64 KB, each one its own reservation, so that Mono can release what it got
static const ULONG_PTR END = 0x7FFF0000;
static FAlloc real; static char* piece[COUNT]; static SRWLOCK lock = SRWLOCK_INIT; static volatile LONG used, failed;
static void* Low(SIZE_T n, DWORD type, DWORD prot) {   // free memory below 2 GB
    MEMORY_BASIC_INFORMATION m; for (ULONG_PTR a = STEP; a < END && VirtualQuery((void*)a, &m, sizeof m);) {
        ULONG_PTR e = (ULONG_PTR)m.BaseAddress + m.RegionSize, b = (a + STEP - 1) & ~(ULONG_PTR)(STEP - 1);
        if (m.State == MEM_FREE && b + n <= e && b + n <= END) if (void* r = real((void*)b, n, type, prot)) return r;
        a = e;
    }
    return nullptr;
}
static void* Take(SIZE_T n, DWORD type, DWORD prot) {
    AcquireSRWLockExclusive(&lock); void* r = nullptr; const int k = (int)((n + STEP - 1) / STEP);
    if (k == 1) { for (auto& p : piece) if (p) { if ((r = real(p, n, MEM_COMMIT, prot))) p = nullptr; break; } }
    else if (k <= COUNT) for (int i = 0; i + k <= COUNT && !r; i++) {
        int j = 0; while (j < k && piece[i + j] && piece[i + j] == piece[i] + j * STEP) j++;
        if (j < k) { i += j; continue; }
        char* at = piece[i]; for (j = 0; j < k; j++) { VirtualFree(piece[i + j], 0, MEM_RELEASE); piece[i + j] = nullptr; } r = real(at, n, type, prot);
    }
    ReleaseSRWLockExclusive(&lock); return r ? r : Low(n, type, prot);
}
static LPVOID WINAPI Alloc(LPVOID at, SIZE_T n, DWORD type, DWORD prot) {
    void* p = real(at, n, type, prot); if (!p || at || !(prot & 0xF0) || !(type & MEM_COMMIT) || (ULONG_PTR)p + n <= 0x80000000) return p;
    void* q = Take(n, type | MEM_RESERVE, prot); if (!q) { InterlockedIncrement(&failed); return p; }
    VirtualFree(p, 0, MEM_RELEASE); InterlockedIncrement(&used); return q;
}
// 1: active, 0: not needed (the game loads high), -1: Mono does not fetch its memory this way
static int Install(HMODULE mono) {
    auto nt = [](HMODULE m) { return (IMAGE_NT_HEADERS*)((char*)m + ((IMAGE_DOS_HEADER*)m)->e_lfanew); };
    if (real) return 1; if (nt(GetModuleHandleW(nullptr))->OptionalHeader.DllCharacteristics & IMAGE_DLLCHARACTERISTICS_HIGH_ENTROPY_VA) return 0;
    char* b = (char*)mono; auto& dir = nt(mono)->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT]; if (!dir.VirtualAddress) return -1;
    for (auto d = (IMAGE_IMPORT_DESCRIPTOR*)(b + dir.VirtualAddress); d->Name; d++) {
        if (_stricmp(b + d->Name, "KERNEL32.dll") || !d->OriginalFirstThunk) continue;
        auto n = (IMAGE_THUNK_DATA*)(b + d->OriginalFirstThunk), f = (IMAGE_THUNK_DATA*)(b + d->FirstThunk);
        for (; n->u1.AddressOfData; n++, f++) {
            if (IMAGE_SNAP_BY_ORDINAL(n->u1.Ordinal) || strcmp(((IMAGE_IMPORT_BY_NAME*)(b + n->u1.AddressOfData))->Name, "VirtualAlloc")) continue;
            DWORD old; if (!VirtualProtect(&f->u1.Function, 8, PAGE_READWRITE, &old)) return -1;
            real = (FAlloc)f->u1.Function;
            // one stretch below 2 GB, taken from the top of what is free there so that the game's own order stays
            MEMORY_BASIC_INFORMATION m; ULONG_PTR best = 0; for (ULONG_PTR a = STEP; a < END && VirtualQuery((void*)a, &m, sizeof m); a = (ULONG_PTR)m.BaseAddress + m.RegionSize) {
                ULONG_PTR e = min((ULONG_PTR)m.BaseAddress + m.RegionSize, END) & ~(ULONG_PTR)(STEP - 1), s = ((ULONG_PTR)m.BaseAddress + STEP - 1) & ~(ULONG_PTR)(STEP - 1); if (m.State == MEM_FREE && e > s && e - s >= STEP * COUNT) best = e - STEP * COUNT;
            }
            if (best) for (int i = 0; i < COUNT; i++) piece[i] = (char*)real((void*)(best + i * STEP), STEP, MEM_RESERVE, PAGE_EXECUTE_READWRITE);
            InterlockedExchangePointer((void**)&f->u1.Function, (void*)Alloc); VirtualProtect(&f->u1.Function, 8, old, &old); return 1;
        }
    }
    return -1;
}
}
#endif
