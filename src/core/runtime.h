// Windows keeps two settings for the OpenXR runtime, one for 64-bit and one for 32-bit programs. Some VR software only sets the first: 64-bit games then run in VR, 32-bit games wait for a headset that never comes.
// So when the runtime that is set does not answer, the one the other setting names is asked for its version with our number of bits. It lies in the same folder. Nothing in Windows is changed, the choice only counts inside this game.
#pragma once
#include <windows.h>
#include <string>
#pragma comment(lib, "advapi32.lib")
namespace runtime {
    typedef std::wstring W;
    inline W Folder(const W& p) { size_t i = p.find_last_of(L"\\/"); return i == W::npos ? L"" : p.substr(0, i); }
    // bits of a DLL, 0 if it cannot be read
    inline int Bits(const W& dll) {
        HANDLE f = CreateFileW(dll.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr); if (f == INVALID_HANDLE_VALUE) return 0;
        DWORD n = 0, at = 0, sig = 0; WORD m = 0; bool ok = SetFilePointer(f, 60, nullptr, FILE_BEGIN) == 60 && ReadFile(f, &at, 4, &n, nullptr) && n == 4 && SetFilePointer(f, (LONG)at, nullptr, FILE_BEGIN) == at && ReadFile(f, &sig, 4, &n, nullptr) && n == 4 && ReadFile(f, &m, 2, &n, nullptr) && n == 2;
        CloseHandle(f); return !ok || sig != 0x4550 ? 0 : m == 0x8664 ? 64 : m == 0x14c ? 32 : 0;
    }
    // the DLL a runtime's json file names
    inline W Library(const W& json) {
        HANDLE f = CreateFileW(json.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr); if (f == INVALID_HANDLE_VALUE) return L"";
        std::string t(65536, 0); DWORD n = 0; ReadFile(f, &t[0], (DWORD)t.size(), &n, nullptr); CloseHandle(f); t.resize(n); size_t i = t.find("\"library_path\""); if (i == std::string::npos || (i = t.find(':', i)) == std::string::npos || (i = t.find('"', i)) == std::string::npos) return L"";
        std::string v; for (i++; i < t.size() && t[i] != '"'; i++) { if (t[i] == '\\' && i + 1 < t.size()) i++; v += t[i] == '/' ? '\\' : t[i]; } if (v.empty()) return L"";
        wchar_t w[1024]; int c = MultiByteToWideChar(CP_UTF8, 0, v.c_str(), (int)v.size(), w, 1023); W p(w, c > 0 ? c : 0); if (p.size() > 1 && (p[1] == L':' || p[0] == L'\\')) return p; return Folder(json) + L"\\" + p;
    }
    inline W Active(int bits) {
        HKEY k; W r; if (RegOpenKeyExW(HKEY_LOCAL_MACHINE, L"SOFTWARE\\Khronos\\OpenXR\\1", 0, KEY_READ | (bits == 64 ? KEY_WOW64_64KEY : KEY_WOW64_32KEY), &k)) return r;
        wchar_t b[1024]; DWORD n = sizeof b - 2, type = 0; if (!RegQueryValueExW(k, L"ActiveRuntime", nullptr, &type, (BYTE*)b, &n) && type == REG_SZ) { b[n / 2] = 0; r = b; } RegCloseKey(k); return r;
    }
    // the runtime beside this one that has the wanted number of bits, "" if there is none
    inline W Partner(const W& json, int bits) {
        W d = Folder(json); if (d.empty()) return L""; if (Bits(Library(json)) == bits) return json;
        WIN32_FIND_DATAW f; HANDLE h = FindFirstFileW((d + L"\\*.json").c_str(), &f); W r; if (h == INVALID_HANDLE_VALUE) return r;
        do { W p = d + L"\\" + f.cFileName; if (Bits(Library(p)) == bits) { r = p; break; } } while (FindNextFileW(h, &f)); FindClose(h); return r;
    }
    // what to try when the set one (own) fails: "" when the other setting means the same software or offers nothing
    inline W Second(const W& own, const W& other, int bits) { W p = Partner(other, bits); return p.empty() || (Bits(Library(own)) == bits && !_wcsicmp(Folder(p).c_str(), Folder(own).c_str())) ? L"" : p; }
}
