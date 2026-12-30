# Offline IL2CPP ABI checks

Run `tests\il2cpp\run.cmd` from a Windows command prompt with MSVC x86 and
x64 tools, Roslyn with C# 7.3 support, and .NET Framework 4.8 installed.
The script uses the current Visual Studio installation or locates one with
`vswhere`. All fixture binaries stay under `build\abi`. Keep the synthetic
`GameAssembly.dll` there. It has no place in a game or release package.

The test builds the same managed camera wrappers twice. On x86, `Fn` uses
`X86Method` for a small set of metadata-checked getters and setters.
`il2cpp_runtime_invoke` accepts value arguments by address and returns boxed
values. The provider checks the box class before reading or copying its
contents. Unity's generated method calling conventions and hidden structure
return arguments never enter this path. A failed call retires that binding.
On x64 the fixture exercises the existing managed invocation path.

The suite checks camera selection, boolean and numeric properties, projection
matrices, transform position and rotation, reference arrays, null references,
and high-bit texture pointers. It checks x86 refusal of mismatched metadata,
arguments, results, raw calls and frame hooks. It also exercises the host's
cdecl callback types across collection, clears the synchronous fixture
callbacks, drains wrapper handles and unloads the test AppDomain.

A separate launcher test extracts the x64 IL2CPP assembly and a shared Mono
marker into a fresh directory. It checks the architecture gates without
starting the launcher or inspecting running applications.

## Release boundary

32-bit IL2CPP remains unsupported. The launcher and loader still refuse it,
and only the x64 IL2CPP assembly ships. The fixture has no actual Unity
runtime, graphics resources, concurrent frame hooks or game shutdown. Before
enabling a host, validate the remaining startup and rendering methods,
generated callback signatures per supported Unity version, and a shutdown
protocol that stops new callbacks and waits for active ones before releasing
delegates and handles. A successful test AppDomain unload only covers the
synchronous fixture.
