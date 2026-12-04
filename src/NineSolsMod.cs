using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

internal static class NineSolsMod
{
    internal const string Version = "0.1.4";
    internal const string BundleHash = "93AC71A60476FF4FE9518EF82F48BAB15380E77C718A46CF37495F45FBECFB99";
    internal const string PluginHash = "7926E7E99573454148178F595E25084156971DAFBAC73FCAADDA12FB9EC2F899";
    private const string LoaderHash = "0F39399EBA05DEA9419781187AE2A6B0555AFCDF1859F1319B6213BE7729013B";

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
        if (!File.Exists(plugin) ||
            !(BundledLoaderPresent(Path.Combine(root, "winhttp.dll")) ||
              BundledLoaderPresent(Path.Combine(root, "version.dll"))) ||
            !ConfiguredSearchPath(root) ||
            !File.Exists(Path.Combine(root, "BepInEx", "core", "BepInEx.Preloader.dll")) ||
            !File.Exists(Path.Combine(root, "unityjit_win32_corlib", "mscorlib.dll"))) return "0.0.0";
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
                ReadSharedText(log).Contains("Cooperativo local iniciado.");
        }
        catch { return false; }
    }

    internal static bool PluginLoaded(string exe)
    {
        if (InstalledVersion(exe) == "0.0.0") return false;
        try
        {
            string root = Path.GetDirectoryName(exe);
            string log = Path.Combine(root, "BepInEx", "LogOutput.log");
            string plugin = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.dll");
            return File.Exists(log) && File.GetLastWriteTimeUtc(log) >= File.GetLastWriteTimeUtc(plugin) &&
                ReadSharedText(log).Contains("Loading [Nine Sols Local Coop Prototype " + Version + "]");
        }
        catch { return false; }
    }

    private static string ReadSharedText(string path)
    {
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var reader = new StreamReader(stream, Encoding.UTF8, true)) return reader.ReadToEnd();
    }

    private static bool BundledLoaderPresent(string path)
    {
        try { return File.Exists(path) && Hash(File.ReadAllBytes(path)) == LoaderHash; }
        catch { return false; }
    }

    private static bool ConfiguredSearchPath(string root)
    {
        try
        {
            string config = Path.Combine(root, "doorstop_config.ini");
            return File.Exists(config) && File.ReadAllText(config).Contains(
                "dll_search_path_override = " + Path.Combine(root, "unityjit_win32_corlib"));
        }
        catch { return false; }
    }

    internal static bool WillUseAlternativeLoader(string exe)
    {
        if (!Exists(exe)) return false;
        var root = Path.GetDirectoryName(exe);
        var plugins = Path.Combine(root, "BepInEx", "plugins");
        return AlternativeLoaderActive(exe) ||
            ((File.Exists(Path.Combine(plugins, "LocalCoopPrototype.version")) ||
              File.Exists(Path.Combine(plugins, "LocalCoopPrototype.dll"))) &&
             !File.Exists(Path.Combine(root, "BepInEx", "LogOutput.log")));
    }

    internal static bool AlternativeLoaderActive(string exe)
    {
        return Exists(exe) && File.Exists(Path.Combine(Path.GetDirectoryName(exe),
            "BepInEx", "plugins", "cooplauncher-loader-version.txt"));
    }

    internal static bool LoadedSince(string exe, DateTime startedUtc)
    {
        if (!PluginLoaded(exe)) return false;
        try
        {
            string log = Path.Combine(Path.GetDirectoryName(exe), "BepInEx", "LogOutput.log");
            return File.GetLastWriteTimeUtc(log) >= startedUtc.AddSeconds(-2);
        }
        catch { return false; }
    }

    internal static string DiagnosticReport(string exe)
    {
        var report = new StringBuilder();
        report.AppendLine("Nine Sols / Coop Launcher");
        report.AppendLine("Executável escolhido: " + (String.IsNullOrWhiteSpace(exe) ? "nenhum" : exe));
        report.AppendLine("Instalação válida: " + Exists(exe));
        if (!Exists(exe)) report.AppendLine("Problema: " + ExplainInvalidPath(exe));
        string running = RunningExecutable();
        report.AppendLine("Jogo em execução: " + (String.IsNullOrEmpty(running) ? "não detectado" : running));
        if (String.IsNullOrWhiteSpace(exe) || !Directory.Exists(Path.GetDirectoryName(exe))) return report.ToString();
        string root = Path.GetDirectoryName(exe);
        report.AppendLine("Arquitetura do exe: " + PeArchitecture(exe));
        report.AppendLine("UnityPlayer.dll: " + File.Exists(Path.Combine(root, "UnityPlayer.dll")));
        report.AppendLine("GameAssembly.dll: " + File.Exists(Path.Combine(root, "GameAssembly.dll")));
        report.AppendLine("UnityPlayer versão: " + FileVersion(Path.Combine(root, "UnityPlayer.dll")));
        string loader = Path.Combine(root, "winhttp.dll");
        string alternative = Path.Combine(root, "version.dll");
        string plugin = Path.Combine(root, "BepInEx", "plugins", "LocalCoopPrototype.dll");
        string log = Path.Combine(root, "BepInEx", "LogOutput.log");
        report.AppendLine("winhttp.dll: " + File.Exists(loader));
        report.AppendLine("winhttp.dll do pacote: " + BundledLoaderPresent(loader));
        report.AppendLine("winhttp.dll anterior: " + File.Exists(loader + ".cooplauncher.previous"));
        report.AppendLine("winhttp.dll desativado pelo reparo: " + File.Exists(loader + ".cooplauncher.disabled"));
        report.AppendLine("version.dll: " + File.Exists(alternative));
        report.AppendLine("version.dll do pacote: " + BundledLoaderPresent(alternative));
        report.AppendLine("Proxy alternativo ativo: " + File.Exists(Path.Combine(root, "BepInEx", "plugins", "cooplauncher-loader-version.txt")));
        report.AppendLine("doorstop_config.ini: " + File.Exists(Path.Combine(root, "doorstop_config.ini")));
        report.AppendLine("Busca Mono configurada para esta pasta: " + ConfiguredSearchPath(root));
        report.AppendLine("BepInEx.Preloader.dll: " + File.Exists(Path.Combine(root, "BepInEx", "core", "BepInEx.Preloader.dll")));
        report.AppendLine("mscorlib.dll do pacote: " + File.Exists(Path.Combine(root, "unityjit_win32_corlib", "mscorlib.dll")));
        report.AppendLine("Plugin: " + File.Exists(plugin));
        report.AppendLine("Versão dos arquivos presentes: " + InstalledVersion(exe));
        report.AppendLine("LogOutput.log: " + File.Exists(log));
        report.AppendLine("Plugin carregado no log: " + PluginLoaded(exe));
        report.AppendLine("Cooperativo iniciado na partida: " + LoadedSuccessfully(exe));
        report.AppendLine("output_log.txt: " + File.Exists(Path.Combine(root, "output_log.txt")));
        if (File.Exists(Path.Combine(root, "output_log.txt")))
        {
            try { report.AppendLine("output_log.txt modificado em: " + File.GetLastWriteTime(Path.Combine(root, "output_log.txt")).ToString("yyyy-MM-dd HH:mm:ss")); }
            catch { }
        }
        report.AppendLine("DOORSTOP_DISABLE no Windows: " + (Environment.GetEnvironmentVariable("DOORSTOP_DISABLE") ?? "não definido"));
        string runtime = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CoopLauncher", "ninesols.runtime.txt");
        if (File.Exists(runtime))
        {
            try
            {
                string snapshot = File.ReadAllText(runtime);
                if (snapshot.Contains("Executável: " + exe + Environment.NewLine))
                    report.AppendLine("Diagnóstico durante a execução:\n" + snapshot);
            }
            catch { }
        }
        if (!File.Exists(log) && File.Exists(Path.Combine(root, "output_log.txt")))
        {
            try
            {
                report.AppendLine("Últimas linhas de output_log.txt:");
                string outputPath = Path.Combine(root, "output_log.txt");
                using (var stream = new FileStream(outputPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (stream.Length > 32768) stream.Seek(-32768, SeekOrigin.End);
                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    {
                        foreach (string raw in reader.ReadToEnd().Split('\n').Reverse().Take(12).Reverse())
                        {
                            string line = raw.TrimEnd('\r');
                            report.AppendLine(line.Length > 250 ? line.Substring(0, 250) : line);
                        }
                    }
                }
                using (var stream = new FileStream(outputPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    var first = new System.Collections.Generic.List<string>();
                    var errors = new System.Collections.Generic.List<string>();
                    for (int i = 0; i < 10000 && !reader.EndOfStream; i++)
                    {
                        string line = reader.ReadLine() ?? "";
                        if (first.Count < 12) first.Add(line);
                        if (errors.Count < 20 && (line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("exception", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("doorstop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            line.IndexOf("bepinex", StringComparison.OrdinalIgnoreCase) >= 0)) errors.Add(line);
                    }
                    report.AppendLine("Início de output_log.txt:");
                    foreach (string line in first) report.AppendLine(line.Length > 250 ? line.Substring(0, 250) : line);
                    report.AppendLine("Erros e carregamento em output_log.txt:");
                    foreach (string line in errors) report.AppendLine(line.Length > 250 ? line.Substring(0, 250) : line);
                }
            }
            catch (Exception ex) { report.AppendLine("Não foi possível ler output_log.txt: " + ex.Message); }
        }
        if (File.Exists(log))
        {
            try
            {
                report.AppendLine("Últimas mensagens relevantes:");
                foreach (string line in ReadSharedText(log).Split('\n').Reverse()
                    .Where(line => line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf("exception", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf("Local Coop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf("LocalCoop", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Take(12).Reverse()) report.AppendLine(line.Length > 250 ? line.Substring(0, 250) : line);
            }
            catch (Exception ex) { report.AppendLine("Não foi possível ler o log: " + ex.Message); }
        }
        return report.ToString();
    }

    internal static string RuntimeDiagnostic(string exe)
    {
        var report = new StringBuilder();
        report.AppendLine("Executável: " + exe);
        report.AppendLine("Capturado em: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        foreach (var process in Process.GetProcessesByName("NineSols"))
        {
            try
            {
                if (!SameInstallation(exe, process.MainModule.FileName)) continue;
                report.AppendLine("Processo: " + process.Id);
                string[] names = { "winhttp.dll", "version.dll", "dxgi.dll", "UnityPlayer.dll", "mono-2.0-bdwgc.dll" };
                var modules = process.Modules.Cast<ProcessModule>().ToArray();
                foreach (string name in names)
                {
                    var module = modules.FirstOrDefault(m => m.ModuleName.Equals(name, StringComparison.OrdinalIgnoreCase));
                    report.AppendLine(name + " carregado: " + (module == null ? "não" : module.FileName));
                }
                return report.ToString();
            }
            catch (Exception ex) { report.AppendLine("Módulos indisponíveis: " + ex.Message); }
            finally { process.Dispose(); }
        }
        report.AppendLine("Processo não encontrado no instante da captura.");
        return report.ToString();
    }

    internal static bool SameInstallation(string selected, string running)
    {
        if (String.Equals(selected, running, StringComparison.OrdinalIgnoreCase)) return true;
        if (String.IsNullOrEmpty(selected) || String.IsNullOrEmpty(running)) return false;
        string a = selected.Replace('/', '\\');
        string b = running.Replace('/', '\\');
        return a.IndexOf("\\XboxGames\\Nine Sols\\Content\\NineSols.exe", StringComparison.OrdinalIgnoreCase) >= 0 &&
            b.IndexOf("\\WindowsApps\\RedCandleGames.NineSols_", StringComparison.OrdinalIgnoreCase) >= 0 &&
            b.EndsWith("\\NineSols.exe", StringComparison.OrdinalIgnoreCase);
    }

    private static string PeArchitecture(string path)
    {
        try
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            {
                stream.Seek(0x3c, SeekOrigin.Begin);
                int header = reader.ReadInt32();
                if (header < 0 || header > stream.Length - 6) return "PE inválido";
                stream.Seek(header, SeekOrigin.Begin);
                if (reader.ReadUInt32() != 0x4550) return "PE inválido";
                ushort machine = reader.ReadUInt16();
                return machine == 0x8664 ? "x64" : machine == 0x14c ? "x86" : "0x" + machine.ToString("X4");
            }
        }
        catch (Exception ex) { return "indisponível: " + ex.Message; }
    }

    private static string FileVersion(string path)
    {
        try { return File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileVersion ?? "desconhecida" : "não encontrado"; }
        catch (Exception ex) { return "indisponível: " + ex.Message; }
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
        var alternativeMarker = Path.Combine(root, "BepInEx", "plugins", "cooplauncher-loader-version.txt");
        bool useAlternative = WillUseAlternativeLoader(exe);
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
            byte[] loaderBytes;
            using (var input = loader.Open())
            using (var output = new MemoryStream())
            {
                input.CopyTo(output);
                loaderBytes = output.ToArray();
            }
            if (Hash(loaderBytes) != LoaderHash)
                throw new InvalidDataException("Carregador Nine Sols não corresponde ao pacote.");
            var alternative = Path.Combine(root, "version.dll");
            var primary = Path.Combine(root, "winhttp.dll");
            var disabled = primary + ".cooplauncher.disabled";
            if (useAlternative && File.Exists(alternative) && !BundledLoaderPresent(alternative))
                throw new InvalidOperationException("Esta instalação já tem um version.dll diferente. O Coop Launcher não vai substituí-lo. Clique Copiar diagnóstico e envie o texto.");
            if (useAlternative && File.Exists(primary) && File.Exists(disabled))
                throw new InvalidOperationException("Há dois carregadores winhttp.dll nesta instalação. Clique Copiar diagnóstico antes de reparar.");
            var absoluteRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (var entry in archive.Entries)
            {
                if (String.IsNullOrEmpty(entry.Name)) continue;
                if (useAlternative && entry.FullName.Equals("winhttp.dll", StringComparison.OrdinalIgnoreCase)) continue;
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
            if (useAlternative)
            {
                if (!File.Exists(alternative)) File.WriteAllBytes(alternative, loaderBytes);
                if (File.Exists(primary)) File.Move(primary, disabled);
                File.WriteAllText(alternativeMarker, "version.dll");
            }
            string configPath = Path.Combine(root, "doorstop_config.ini");
            string configText = File.ReadAllText(configPath);
            const string relativeSearch = "dll_search_path_override = unityjit_win32_corlib";
            if (!configText.Contains(relativeSearch))
                throw new InvalidDataException("O pacote do Nine Sols não contém a configuração esperada do Mono.");
            File.WriteAllText(configPath, configText.Replace(relativeSearch,
                "dll_search_path_override = " + Path.Combine(root, "unityjit_win32_corlib")));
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
