using System;
using System.IO;
using System.Reflection;
using GUVR.App;

static class LauncherTests
{
    static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
    }

    static int Main()
    {
        try
        {
            Check(new Game { X64 = false, Il2Cpp = false }.Ok, "x86 Mono");
            Check(new Game { X64 = true, Il2Cpp = false }.Ok, "x64 Mono");
            Check(new Game { X64 = true, Il2Cpp = true }.Ok, "x64 IL2CPP");
            Check(!new Game { X64 = false, Il2Cpp = true }.Ok, "x86 IL2CPP must remain blocked");

            // Exercise resource extraction alone. Engine.Init also touches user data and IPC.
            string bin = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "package-" + Guid.NewGuid().ToString("N"));
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            typeof(Engine).GetField("bin", flags).SetValue(null, bin);
            typeof(Engine).GetMethod("Unpack", flags).Invoke(null, null);
            string host = Path.Combine(bin, "x64", "GUVR.Il2Cpp.dll");
            Check(AssemblyName.GetAssemblyName(host).ProcessorArchitecture == ProcessorArchitecture.Amd64, "wrong host");
            Check(!File.Exists(Path.Combine(bin, "x86", "GUVR.Il2Cpp.dll")), "x64 host in x86 folder");
            foreach (string arch in new[] { "x86", "x64" })
                Check(File.Exists(Path.Combine(bin, arch, "GUVR.Managed.dll")), "shared Mono resource " + arch);
            Console.WriteLine("PASS - launcher guards and IL2CPP resource extraction");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
