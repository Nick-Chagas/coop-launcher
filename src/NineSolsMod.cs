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

    internal static bool IsSelectedExecutable(string exe)
    {
        return !String.IsNullOrWhiteSpace(exe) && File.Exists(exe) &&
            Path.GetFileName(exe).Equals("NineSols.exe", StringComparison.OrdinalIgnoreCase);
    }

    internal static string ExplainInvalidPath(string exe)
    {
        if (String.IsNullOrWhiteSpace(exe)) return "Nenhum executável do Nine Sols foi escolhido.";
        if (!File.Exists(exe)) return "O executável escolhido não existe mais: " + exe;
        if (!Path.GetFileName(exe).Equals("NineSols.exe", StringComparison.OrdinalIgnoreCase))
            return "O arquivo escolhido não é NineSols.exe: " + exe;
        return "NineSols.exe foi encontrado, mas falta NineSols_Data\\Managed\\Assembly-CSharp.dll na mesma instalação: " + exe;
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
                    Path.Combine(root, "Games", "Nine Sols", "NineSols.exe"),
                    Path.Combine(root, "Hydra", "Nine Sols", "NineSols.exe"),
                    Path.Combine(root, "Hydra", "Games", "Nine Sols", "NineSols.exe")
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

    internal static bool LoadedSuccessfully(string exe)
    {
        if (InstalledVersion(exe) == "0.0.0") return false;
        try
        {
            var root = Path.GetDirectoryName(exe);
            var log = Path.Combine(root, "BepInEx", "LogOutput.log");
            var plugin = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.dll");
            return File.Exists(log) && File.GetLastWriteTimeUtc(log) >= File.GetLastWriteTimeUtc(plugin) &&
                File.ReadAllText(log).Contains("Cooperativo local iniciado.");
        }
        catch { return false; }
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
        if (!Exists(exe)) throw new FileNotFoundException(ExplainInvalidPath(exe));
        if (Process.GetProcessesByName("NineSols").Length != 0)
            throw new InvalidOperationException("Feche Nine Sols antes de instalar ou atualizar o mod.");
        if (!Hash(bytes).Equals(bundleHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("O pacote Nine Sols não passou na verificação SHA-256.");
        var root = Path.GetDirectoryName(exe);
        VerifyWritable(root);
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
            var absoluteRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (var entry in archive.Entries)
            {
                if (String.IsNullOrEmpty(entry.Name)) continue;
                var target = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                if (!target.StartsWith(absoluteRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Caminho inválido no pacote Nine Sols.");
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using (var input = entry.Open())
                using (var output = new MemoryStream())
                {
                    input.CopyTo(output);
                    var content = output.ToArray();
                    if (File.Exists(target))
                    {
                        if (Hash(File.ReadAllBytes(target)) == Hash(content)) continue;
                        // Preserve a previous loader or configuration so another mod setup can be restored.
                        var backup = target + ".cooplauncher.previous";
                        if (!File.Exists(backup)) File.Copy(target, backup);
                    }
                    File.WriteAllBytes(target, content);
                }
            }
        }
        var installedPlugin = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.dll");
        if (!Hash(File.ReadAllBytes(installedPlugin)).Equals(pluginHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("A instalação do mod Nine Sols não passou na verificação final.");
        File.WriteAllText(Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.version"),
            version + "|" + pluginHash);
    }

    private static void VerifyWritable(string root)
    {
        var probe = Path.Combine(root, ".cooplauncher-write-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new UnauthorizedAccessException("A pasta do Nine Sols está protegida: " + root +
                ". No Xbox, escolha uma instalação em pasta modificável. Se usar outra instalação, selecione o NineSols.exe dessa pasta no Coop Launcher.", ex);
        }
        catch (IOException ex)
        {
            throw new IOException("Não foi possível escrever na pasta do Nine Sols: " + root +
                ". Escolha o NineSols.exe da instalação que você realmente abre.", ex);
        }
    }

    internal static void Launch(string exe, bool withMod)
    {
        if (!Exists(exe)) throw new FileNotFoundException("Nine Sols não foi localizado.");
        if (withMod && InstalledVersion(exe) == "0.0.0")
            throw new FileNotFoundException("Instale o mod antes de jogar em dupla.");
        var info = new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = withMod };
        if (!withMod) info.EnvironmentVariables["DOORSTOP_DISABLE"] = "1";
        Process.Start(info);
    }

    internal static string RunningExecutable()
    {
        foreach (var process in Process.GetProcessesByName("NineSols"))
        {
            try { return process.MainModule.FileName; }
            catch { }
            finally { process.Dispose(); }
        }
        return null;
    }

    private static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
    }
}
