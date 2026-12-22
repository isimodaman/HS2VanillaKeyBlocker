using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("HS2 Vanilla Key Blocker")]
[assembly: AssemblyDescription("Blocks chosen keys for the vanilla game only, leaving them free for plugin hotkeys")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("isimodaman")]
[assembly: AssemblyProduct("HS2 Vanilla Key Blocker")]
[assembly: AssemblyCopyright("Copyright (c) 2026 isimodaman")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

[assembly: ComVisible(false)]
[assembly: Guid("3b8e6f2a-5d14-4c7e-9a61-0f2c8d7b4e95")]

// NOTE: VanillaKeyBlocker.cs の PLUGIN_VERSION と揃えること。
// BepInEx が表示する版は PLUGIN_VERSION 側が正で、この属性は DLL の
// ファイルプロパティにのみ影響する。
[assembly: AssemblyVersion("0.3.0.0")]
[assembly: AssemblyFileVersion("0.3.0.0")]
