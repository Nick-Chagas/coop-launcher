using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

internal static class StardewMod
{
    internal const string Version = "0.3.1";
    private const string SmapiUrl = "https://github.com/Pathoschild/SMAPI/releases/download/4.5.2/SMAPI-4.5.2-installer.zip";
    private const string SmapiHash = "DD01DDCA7B566BFE0D3B3D2D03833496ABC56C53DA976241F2AB443F5484ACC4";
    private const string InfoUrl = "https://github.com/Annosz/UIInfoSuite2/releases/download/v2.3.7/UIInfoSuite2.v2.3.7.zip";
    private const string InfoHash = "27AD51A664D37DB1AEFFC51BFA8493966F99614FC106383B18AE2FA5B800F975";

    internal static bool Exists(string exe)
    {
        return !String.IsNullOrEmpty(exe) && File.Exists(exe) &&
            String.Equals(Path.GetFileName(exe), "Stardew Valley.exe", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(Path.Combine(Path.GetDirectoryName(exe), "Stardew Valley.dll"));
    }

    internal static string FindInstalledGame()
    {
        string[] candidates = {
            @"C:\XboxGames\Stardew Valley\Content\Stardew Valley.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "Stardew Valley", "Stardew Valley.exe"),
            @"C:\Program Files\Steam\steamapps\common\Stardew Valley\Stardew Valley.exe"
        };
        string found = candidates.FirstOrDefault(Exists);
        if (found != null) return found;
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                string root = drive.RootDirectory.FullName;
                string[] onDrive = {
                    Path.Combine(root, "XboxGames", "Stardew Valley", "Content", "Stardew Valley.exe"),
                    Path.Combine(root, "SteamLibrary", "steamapps", "common", "Stardew Valley", "Stardew Valley.exe"),
                    Path.Combine(root, "Steam", "steamapps", "common", "Stardew Valley", "Stardew Valley.exe"),
                    Path.Combine(root, "Games", "Stardew Valley", "Stardew Valley.exe")
                };
                found = onDrive.FirstOrDefault(Exists);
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
        string root = Path.GetDirectoryName(exe);
        string own = Path.Combine(root, "Mods", "CoopValley", "manifest.json");
        if (!File.Exists(Path.Combine(root, "StardewModdingAPI.exe")) ||
            !File.Exists(Path.Combine(root, "Mods", "CoopValley", "CoopValley.dll")) ||
            !File.Exists(Path.Combine(root, "Mods", "UIInfoSuite2", "UIInfoSuite2.dll")) || !File.Exists(own)) return "0.0.0";
        try
        {
            Match version = Regex.Match(File.ReadAllText(own), "\"Version\"\\s*:\\s*\"([0-9.]+)\"");
            return version.Success ? version.Groups[1].Value : "0.0.0";
        }
        catch { return "0.0.0"; }
    }

    internal static void InstallBundled(string exe)
    {
        using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("StardewCoopBundle.zip"))
        {
            if (resource == null) throw new InvalidDataException("Vale em Equipe não está incluído neste app.");
            using (var memory = new MemoryStream()) { resource.CopyTo(memory); Install(exe, memory.ToArray()); }
        }
    }

    internal static void Install(string exe, byte[] bundle)
    {
        if (!Exists(exe)) throw new FileNotFoundException("Localize Stardew Valley.exe antes de instalar o pacote.");
        if (Process.GetProcessesByName("StardewModdingAPI").Length != 0 || Process.GetProcessesByName("Stardew Valley").Length != 0)
            throw new InvalidOperationException("Feche Stardew Valley antes de instalar ou atualizar o pacote.");
        string root = Path.GetDirectoryName(exe);
        if (!File.Exists(Path.Combine(root, "StardewModdingAPI.exe")))
        {
            byte[] installer = Download(SmapiUrl, SmapiHash);
            using (var outer = new ZipArchive(new MemoryStream(installer), ZipArchiveMode.Read))
            {
                ZipArchiveEntry data = outer.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').EndsWith("internal/windows/install.dat", StringComparison.OrdinalIgnoreCase));
                if (data == null) throw new InvalidDataException("SMAPI oficial não contém o instalador Windows.");
                using (var memory = new MemoryStream())
                {
                    using (Stream input = data.Open()) input.CopyTo(memory);
                    Extract(memory.ToArray(), root);
                }
            }
            File.Copy(Path.Combine(root, "Stardew Valley.deps.json"), Path.Combine(root, "StardewModdingAPI.deps.json"), true);
        }
        DisablePreviousPause(root);
        if (!File.Exists(Path.Combine(root, "Mods", "UIInfoSuite2", "UIInfoSuite2.dll")))
            Extract(Download(InfoUrl, InfoHash), Path.Combine(root, "Mods"));
        ConfigureControllerInfo(root);
        Extract(bundle, Path.Combine(root, "Mods"));
    }

    private static void DisablePreviousPause(string root)
    {
        string folder = Path.Combine(root, "Mods", "PauseInMultiplayer");
        string manifest = Path.Combine(folder, "manifest.json");
        if (!Directory.Exists(folder) || !File.Exists(manifest) ||
            !File.ReadAllText(manifest).Contains("mishmaash.PauseInMultiplayer")) return;
        string disabled = Path.Combine(root, "Mods", ".PauseInMultiplayer-disabled-by-Vale");
        if (Directory.Exists(disabled)) disabled += "-" + Guid.NewGuid().ToString("N");
        Directory.Move(folder, disabled);
    }

    private static void ConfigureControllerInfo(string root)
    {
        string infoRoot = Path.Combine(root, "Mods", "UIInfoSuite2");
        string config = Path.Combine(infoRoot, "config.json");
        if (!File.Exists(config))
        {
            File.WriteAllText(config,
                "{\"ShowOneRange\":\"LeftControl, RightStick\",\"ShowAllRange\":\"LeftControl + LeftAlt, LeftTrigger + RightStick\"}");
        }
        else
        {
            string text = File.ReadAllText(config);
            text = Regex.Replace(text, "(\"ShowOneRange\"\\s*:\\s*)\"LeftControl\"", "${1}\"LeftControl, RightStick\"");
            text = Regex.Replace(text, "(\"ShowAllRange\"\\s*:\\s*)\"LeftControl \\+ LeftAlt\"", "${1}\"LeftControl + LeftAlt, LeftTrigger + RightStick\"");
            File.WriteAllText(config, text);
        }
        string data = Path.Combine(infoRoot, "data");
        Directory.CreateDirectory(data);
        string defaults = Path.Combine(data, "JohnDoe_123456789.json");
        if (!File.Exists(defaults)) File.WriteAllText(defaults, "{\"ButtonControlShow\":true}");
        foreach (string path in Directory.GetFiles(data, "*.json"))
        {
            string text = File.ReadAllText(path);
            string updated = Regex.Replace(text, "(\"ButtonControlShow\"\\s*:\\s*)false", "${1}true", RegexOptions.IgnoreCase);
            if (!Regex.IsMatch(updated, "\"ButtonControlShow\"\\s*:"))
                updated = Regex.IsMatch(updated, "^\\s*\\{\\s*\\}\\s*$")
                    ? "{\"ButtonControlShow\":true}"
                    : Regex.Replace(updated, "^\\s*\\{", "{\"ButtonControlShow\":true,", RegexOptions.Singleline);
            if (updated != text) File.WriteAllText(path, updated);
        }
    }

    internal static void Launch(string exe, bool withMods)
    {
        if (!Exists(exe)) throw new FileNotFoundException("Stardew Valley não foi localizado.");
        string root = Path.GetDirectoryName(exe);
        string target = withMods ? Path.Combine(root, "StardewModdingAPI.exe") : exe;
        if (!File.Exists(target)) throw new FileNotFoundException("Instale Vale em Equipe antes de jogar com mods.");
        Process.Start(new ProcessStartInfo(target) { WorkingDirectory = root, UseShellExecute = true });
    }

    private static byte[] Download(string url, string hash)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var client = new WebClient())
        {
            client.Headers[HttpRequestHeader.UserAgent] = "CoopLauncher/0.8.1";
            byte[] bytes = client.DownloadData(url);
            using (var sha = SHA256.Create())
            {
                string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
                if (!actual.Equals(hash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("O download oficial não corresponde ao SHA-256 esperado.");
            }
            return bytes;
        }
    }

    private static void Extract(byte[] bytes, string destination)
    {
        Directory.CreateDirectory(destination);
        string basePath = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        using (var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            if (String.IsNullOrEmpty(entry.Name)) continue;
            string path = Path.GetFullPath(Path.Combine(destination, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
            if (!path.StartsWith(basePath, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Caminho inválido no pacote.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (Stream input = entry.Open())
            using (Stream output = File.Create(path)) input.CopyTo(output);
        }
    }
}
