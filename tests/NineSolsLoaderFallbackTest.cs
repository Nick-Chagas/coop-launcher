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
        Check(!File.Exists(Path.Combine(root, "version.dll")), "first install switched too early");
        Check(NineSolsMod.WillUseAlternativeLoader(game), "missing log should trigger repair");
        NineSolsMod.Install(game, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version);
        Check(!File.Exists(Path.Combine(root, "winhttp.dll")), "repair left both loaders");
        Check(File.Exists(Path.Combine(root, "version.dll")), "repair lacks version.dll");
        Check(File.Exists(Path.Combine(root, "winhttp.dll.cooplauncher.disabled")), "old loader not preserved");
        Check(NineSolsMod.InstalledVersion(game) == "0.1.4", "installed version not recognized");
        NineSolsMod.Install(game, zip, NineSolsMod.BundleHash, NineSolsMod.PluginHash, NineSolsMod.Version);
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
