using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

internal static class NineSolsMod
{
    internal const string Version = "0.1.3";
    internal const string BundleHash = "ADE2EDDEB98DE2CEAD4DE466380D9B074E7D5FC046D4B984A84835CA5F160668";
    internal const string PluginHash = "5B1A6E27B05E97ACFB4021570383F5E920BD58ADEDC8DEC7F94F9CB2F7A7A6B7";

    internal static bool Exists(string exe)
    {
        return !String.IsNullOrWhiteSpace(exe) && File.Exists(exe) &&
            Path.GetFileName(exe).Equals("NineSols.exe", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(Path.Combine(Path.GetDirectoryName(exe), "NineSols_Data", "Managed", "Assembly-CSharp.dll"));
    }

    internal static string FindInstalledGame()
    {
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                var root = drive.RootDirectory.FullName;
                var paths = new[] {
                    Path.Combine(root, "XboxGames", "Nine Sols", "Content", "NineSols.exe"),
                    Path.Combine(root, "SteamLibrary", "steamapps", "common", "Nine Sols", "NineSols.exe"),
                    Path.Combine(root, "Program Files (x86)", "Steam", "steamapps", "common", "Nine Sols", "NineSols.exe"),
                    Path.Combine(root, "Games", "Nine Sols", "NineSols.exe")
                };
                var found = paths.FirstOrDefault(Exists);
                if (found != null) return found;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    internal static string InstalledVersion(string exe)
    {
        if (!Exists(exe)) return "0.0.0";
        var root = Path.GetDirectoryName(exe);
        var plugin = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.dll");
        if (!File.Exists(plugin) || !File.Exists(Path.Combine(root, "winhttp.dll")) ||
            !File.Exists(Path.Combine(root, "BepInEx", "core", "BepInEx.Preloader.dll"))) return "0.0.0";
        var hash = Hash(File.ReadAllBytes(plugin));
        if (hash.Equals(PluginHash, StringComparison.OrdinalIgnoreCase)) return Version;
        var marker = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.version");
        if (File.Exists(marker))
        {
            var parts = File.ReadAllText(marker).Trim().Split('|');
            System.Version parsed;
            if (parts.Length == 2 && System.Version.TryParse(parts[0], out parsed) &&
                hash.Equals(parts[1], StringComparison.OrdinalIgnoreCase)) return parts[0];
        }
        return "outra versão";
    }

    internal static void InstallBundled(string exe)
    {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("NineSolsCoop.zip"))
        {
            if (stream == null) throw new InvalidDataException("O pacote do Nine Sols não está incluído no app.");
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                Install(exe, memory.ToArray(), BundleHash, PluginHash, Version);
            }
        }
    }

    internal static void Install(string exe, byte[] bytes, string bundleHash, string pluginHash, string version)
    {
        if (!Exists(exe)) throw new FileNotFoundException("Localize NineSols.exe antes de instalar o mod.");
        if (Process.GetProcessesByName("NineSols").Length != 0)
            throw new InvalidOperationException("Feche Nine Sols antes de instalar ou atualizar o mod.");
        if (!Hash(bytes).Equals(bundleHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("O pacote Nine Sols não passou na verificação SHA-256.");
        var root = Path.GetDirectoryName(exe);
        using (var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
        {
            var plugin = archive.GetEntry("BepInEx/plugins/LocalCoopPrototype.dll");
            var loader = archive.GetEntry("winhttp.dll");
            if (plugin == null || loader == null) throw new InvalidDataException("Pacote Nine Sols incompleto.");
            using (var input = plugin.Open())
            using (var output = new MemoryStream())
            {
                input.CopyTo(output);
                if (!Hash(output.ToArray()).Equals(pluginHash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Plugin Nine Sols não corresponde ao pacote.");
            }
            var existingLoader = Path.Combine(root, "winhttp.dll");
            if (File.Exists(existingLoader))
            {
                using (var input = loader.Open())
                using (var output = new MemoryStream())
                {
                    input.CopyTo(output);
                    if (Hash(File.ReadAllBytes(existingLoader)) != Hash(output.ToArray()))
                        throw new InvalidOperationException("Outro loader winhttp.dll já está instalado. A instalação foi preservada.");
                }
            }
            var absoluteRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (var entry in archive.Entries)
            {
                if (String.IsNullOrEmpty(entry.Name)) continue;
                var target = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                if (!target.StartsWith(absoluteRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Caminho inválido no pacote Nine Sols.");
                // Keep settings and existing loader files from another BepInEx installation.
                if (File.Exists(target) && !entry.FullName.Equals("BepInEx/plugins/LocalCoopPrototype.dll", StringComparison.OrdinalIgnoreCase))
                    continue;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using (var input = entry.Open())
                using (var output = File.Create(target)) input.CopyTo(output);
            }
        }
        var installedPlugin = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.dll");
        if (!Hash(File.ReadAllBytes(installedPlugin)).Equals(pluginHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("A instalação do mod Nine Sols não passou na verificação final.");
        File.WriteAllText(Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.version"),
            version + "|" + pluginHash);
    }

    internal static void Launch(string exe, bool withMod)
    {
        if (!Exists(exe)) throw new FileNotFoundException("Nine Sols não foi localizado.");
        if (withMod && InstalledVersion(exe) == "0.0.0")
            throw new FileNotFoundException("Instale o mod antes de jogar em dupla.");
        var info = new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false };
        if (!withMod) info.EnvironmentVariables["DOORSTOP_DISABLE"] = "1";
        Process.Start(info);
    }

    private static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
    }
}
