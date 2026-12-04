using System;
using System.IO;

internal static class LoaderFallbackTest
{
    private static string Game(string basePath)
    {
        var game = Path.Combine(basePath, "NineSols.exe");
        var managed = Path.Combine(basePath, "NineSols_Data", "Managed");
        Directory.CreateDirectory(managed);
        File.WriteAllText(game, "mock executable");
        File.WriteAllText(Path.Combine(managed, "Assembly-CSharp.dll"), "mock managed");
        return game;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static int Main(string[] args)
    {
        var zip = File.ReadAllBytes(args[0]);
        var root = Path.Combine(args[1], Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var game = Game(root);
        NineSolsMod.Install(game, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version);
        Check(File.Exists(Path.Combine(root, "winhttp.dll")), "first install lacks winhttp");
        Check(File.ReadAllText(Path.Combine(root, "doorstop_config.ini")).Contains(
            "dll_search_path_override = " + Path.Combine(root, "unityjit_win32_corlib")),
            "Mono search path was not absolute");
        Check(NineSolsMod.InstalledVersion(game) == "0.1.4", "configuration was not recognized");
        Check(!File.Exists(Path.Combine(root, "version.dll")), "first install switched too early");
        Check(NineSolsMod.WillUseAlternativeLoader(game), "missing log should trigger repair");
        NineSolsMod.Install(game, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version);
        Check(!File.Exists(Path.Combine(root, "winhttp.dll")), "repair left both loaders");
        Check(File.Exists(Path.Combine(root, "version.dll")), "repair lacks version.dll");
        Check(File.Exists(Path.Combine(root, "winhttp.dll.cooplauncher.disabled")), "old loader not preserved");
        Check(NineSolsMod.InstalledVersion(game) == "0.1.4", "installed version not recognized");
        NineSolsMod.Install(game, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version);
        string log = Path.Combine(root, "BepInEx", "LogOutput.log");
        File.WriteAllText(log, "Loading [Nine Sols Local Coop Prototype 0.1.4]\n");
        Check(NineSolsMod.PluginLoaded(game), "plugin load was not detected at title screen");
        Check(!NineSolsMod.LoadedSuccessfully(game), "runtime was reported ready at title screen");
        File.AppendAllText(log, "Cooperativo local iniciado.\n");
        Check(NineSolsMod.LoadedSuccessfully(game), "runtime start was not detected");
        Check(NineSolsMod.SameInstallation(@"C:\XboxGames\Nine Sols\Content\NineSols.exe",
            @"C:\Program Files\WindowsApps\RedCandleGames.NineSols_1.0.22.0_x64__10t6522ex6jht\NineSols.exe"),
            "Xbox projection was not recognized");
        var collisionRoot = Path.Combine(args[1], Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(collisionRoot);
        var collisionGame = Game(collisionRoot);
        NineSolsMod.Install(collisionGame, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version);
        File.WriteAllText(Path.Combine(collisionRoot, "version.dll"), "another loader");
        bool blocked = false;
        try { NineSolsMod.Install(collisionGame, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version); }
        catch (InvalidOperationException) { blocked = true; }
        Check(blocked, "foreign version.dll was overwritten");
        Check(File.ReadAllText(Path.Combine(collisionRoot, "version.dll")) == "another loader", "foreign loader changed");
        Console.WriteLine("Fallback, reinstall and foreign-loader checks passed.");
        return 0;
    }
}
