using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Xml;
using Microsoft.Win32;

internal static class CoopLauncherModern
{
    private static Window window;
    private static ScrollViewer explorePage;
    private static ScrollViewer libraryPage;
    private static Button exploreNav;
    private static Button libraryNav;
    private static Button addButton;
    private static Button primary;
    private static Button restore;
    private static Button battleOriginalButton;
    private static TextBlock gamePath;
    private static TextBlock statusTitle;
    private static TextBlock statusDetail;
    private static System.Windows.Shapes.Ellipse statusDot;
    private static FrameworkElement emptyLibrary;
    private static FrameworkElement libraryGame;
    private static FrameworkElement hollowLibraryGame;
    private static FrameworkElement rhythmLibraryGame;
    private static FrameworkElement stardewLibraryGame;
    private static FrameworkElement nineSolsLibraryGame;
    private static Button rhythmPrimaryButton;
    private static Button rhythmUpdateButton;
    private static Button rhythmOriginalButton;
    private static TextBlock rhythmStatus;
    private static TextBlock rhythmGamePath;
    private static Button stardewPrimaryButton;
    private static Button stardewUpdateButton;
    private static Button stardewOriginalButton;
    private static TextBlock stardewStatus;
    private static TextBlock stardewGamePath;
    private static Button hollowAddButton;
    private static Button hollowPrimaryButton;
    private static Button hollowSkinButton;
    private static Button hollowUpdateButton;
    private static Button battleUpdateButton;
    private static Button updatesButton;
    private static TextBlock updatesStatus;
    private static Button hollowOriginalButton;
    private static TextBlock hollowGamePath;
    private static TextBlock hollowStatusTitle;
    private static TextBlock hollowStatusDetail;
    private static TextBlock hollowModBadge;
    private static TextBlock battleModVersion;
    private static string selectedExe;
    private static string hollowExe;
    private static string rhythmExe;
    private static string stardewExe;
    private static string nineSolsExe;
    private static bool added;
    private static bool hollowAdded;
    private static bool rhythmAdded;
    private static bool stardewAdded;
    private static bool nineSolsAdded;
    private static string selectedGame;
    private static ModState state;

    [STAThread]
    private static void Main()
    {
        var app = new Application();
        app.DispatcherUnhandledException += (sender, args) =>
        {
            MessageBox.Show(args.Exception.Message, "Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CoopLauncher.xaml"))
        using (XmlReader reader = XmlReader.Create(stream)) window = (Window)XamlReader.Load(reader);
        explorePage = Find<ScrollViewer>("ExplorePage");
        libraryPage = Find<ScrollViewer>("LibraryPage");
        exploreNav = Find<Button>("ExploreNav");
        libraryNav = Find<Button>("LibraryNav");
        addButton = Find<Button>("AddButton");
        primary = Find<Button>("PrimaryButton");
        restore = Find<Button>("RestoreButton");
        battleOriginalButton = Find<Button>("BattleOriginalButton");
        gamePath = Find<TextBlock>("GamePath");
        statusTitle = Find<TextBlock>("StatusTitle");
        statusDetail = Find<TextBlock>("StatusDetail");
        statusDot = Find<System.Windows.Shapes.Ellipse>("StatusDot");
        emptyLibrary = Find<FrameworkElement>("EmptyLibrary");
        libraryGame = Find<FrameworkElement>("LibraryGame");
        hollowLibraryGame = Find<FrameworkElement>("HollowLibraryGame");
        rhythmLibraryGame = Find<FrameworkElement>("RhythmLibraryGame");
        stardewLibraryGame = Find<FrameworkElement>("StardewLibraryGame");
        nineSolsLibraryGame = Find<FrameworkElement>("NineSolsLibraryGame");
        hollowAddButton = Find<Button>("HollowAddButton");
        hollowPrimaryButton = Find<Button>("HollowPrimaryButton");
        hollowSkinButton = Find<Button>("HollowSkinButton");
        hollowUpdateButton = Find<Button>("HollowUpdateButton");
        battleUpdateButton = Find<Button>("BattleUpdateButton");
        updatesButton = Find<Button>("UpdatesButton");
        updatesStatus = Find<TextBlock>("UpdatesStatus");
        hollowOriginalButton = Find<Button>("HollowOriginalButton");
        hollowGamePath = Find<TextBlock>("HollowGamePath");
        hollowStatusTitle = Find<TextBlock>("HollowStatusTitle");
        hollowStatusDetail = Find<TextBlock>("HollowStatusDetail");
        hollowModBadge = Find<TextBlock>("HollowModBadge");
        battleModVersion = Find<TextBlock>("BattleModVersion");
        rhythmPrimaryButton = Find<Button>("RhythmPrimaryButton");
        rhythmUpdateButton = Find<Button>("RhythmUpdateButton");
        rhythmOriginalButton = Find<Button>("RhythmOriginalButton");
        rhythmStatus = Find<TextBlock>("RhythmStatus");
        rhythmGamePath = Find<TextBlock>("RhythmGamePath");
        stardewPrimaryButton = Find<Button>("StardewPrimaryButton");
        stardewUpdateButton = Find<Button>("StardewUpdateButton");
        stardewOriginalButton = Find<Button>("StardewOriginalButton");
        stardewStatus = Find<TextBlock>("StardewStatus");
        stardewGamePath = Find<TextBlock>("StardewGamePath");
        LoadArtwork();
        exploreNav.Click += (s, e) => ShowExplore();
        libraryNav.Click += (s, e) => ShowLibrary();
        Find<Button>("GalleryHollow").Click += (s, e) => SelectGame("hollow");
        Find<Button>("GalleryBattle").Click += (s, e) => SelectGame("battle");
        Find<Button>("GalleryRhythm").Click += (s, e) => SelectGame("rhythm");
        Find<Button>("GalleryStardew").Click += (s, e) => SelectGame("stardew");
        Find<Button>("GalleryNineSols").Click += (s, e) => SelectGame("ninesols");
        Find<Button>("BackToLibraryButton").Click += (s, e) => ShowLibrary();
        Find<Button>("AboutNav").Click += (s, e) => MessageBox.Show(window,
            "Coop Launcher 0.9.5\n\nAdicione um jogo à biblioteca, localize a instalação ou baixe o arquivo do mod sem instalá-lo.",
            "Sobre o Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
        addButton.Click += (s, e) => AddToLibrary();
        Find<Button>("EmptyExploreButton").Click += (s, e) => ShowExplore();
        Find<Button>("ChooseGameButton").Click += (s, e) => ChooseGame();
        primary.Click += (s, e) => PrimaryAction();
        restore.Click += (s, e) => RestoreAction();
        battleOriginalButton.Click += (s, e) => LaunchBattleOriginal();
        hollowAddButton.Click += (s, e) => AddHollowToLibrary();
        hollowPrimaryButton.Click += (s, e) => HollowPrimaryAction();
        hollowOriginalButton.Click += (s, e) => LaunchHollow("original");
        hollowSkinButton.Click += (s, e) => AddHollowSkin();
        hollowUpdateButton.Click += (s, e) => HollowModAction();
        Find<Button>("HollowDownloadButton").Click += (s, e) => SaveBundledMod("FamilyCoop.dll", "FamilyCoop-0.2.1.dll", "8A36B2AF722DA4DCCA30F9031009EC4903C57B66FE6C99E7AC3EDA4C7394F8E9");
        battleUpdateButton.Click += (s, e) => BattleModAction();
        Find<Button>("BattleDownloadButton").Click += (s, e) => SaveBundledMod("BattleBlock-mod.xml", "BattleBlock-mod-1.3.0.xml", "0F8DD00F034B0904B553FA30DE820B9A13FB7BF1882891293B54DDF455643941");
        Find<Button>("HollowChooseButton").Click += (s, e) => ChooseHollow();
        Find<Button>("RhythmAddButton").Click += (s, e) => AddRhythmToLibrary();
        Find<Button>("RhythmChooseButton").Click += (s, e) => ChooseAndInstallRhythm();
        rhythmPrimaryButton.Click += (s, e) => RhythmPrimaryAction();
        rhythmOriginalButton.Click += (s, e) => LaunchRhythm(false);
        rhythmUpdateButton.Click += (s, e) => RhythmModAction();
        Find<Button>("RhythmDownloadButton").Click += (s, e) => SaveBundledMod("RhythmDoctorBundle.zip", "Pulso-em-Equipe-0.6.2.zip", "969BD5CE499F699546E94CB33E16F79F12FB8E0F7CE6F3BBB9DA8ACD382F25F6");
        Find<Button>("StardewAddButton").Click += (s, e) => AddStardewToLibrary();
        Find<Button>("StardewChooseButton").Click += (s, e) => ChooseStardew();
        stardewPrimaryButton.Click += (s, e) => StardewPrimaryAction();
        stardewOriginalButton.Click += (s, e) => LaunchStardew(false);
        stardewUpdateButton.Click += (s, e) => StardewUpdateAction();
        Find<Button>("StardewDownloadButton").Click += (s, e) => SaveBundledMod("StardewCoopBundle.zip", "Vale-em-Equipe-0.3.1.zip", "0485F37B0B91500F8886101AF4D12DB99E0347B1E9D85E0D3ED2BC88D3273590");
        Find<Button>("NineSolsAddButton").Click += (s, e) => AddNineSolsToLibrary();
        Find<Button>("NineSolsChooseButton").Click += (s, e) => ChooseNineSols();
        Find<Button>("NineSolsPrimaryButton").Click += (s, e) => NineSolsPrimaryAction();
        Find<Button>("NineSolsOriginalButton").Click += (s, e) => LaunchNineSols(false);
        Find<Button>("NineSolsUpdateButton").Click += (s, e) => NineSolsUpdateAction();
        Find<Button>("NineSolsDownloadButton").Click += (s, e) => SaveBundledMod("NineSolsCoop.zip", "NineSolsCoop-0.1.4-preview.zip", NineSolsMod.BundleHash);
        Find<Button>("NineSolsDiagnosticButton").Click += (s, e) => CopyNineSolsDiagnostic();
        updatesButton.Click += (s, e) => CheckUpdates(true);
        selectedExe = LoadSavedPath();
        if (string.IsNullOrEmpty(selectedExe) || !File.Exists(selectedExe)) selectedExe = DefaultSteamPath();
        try { CoopUpdates.LoadBattlePackage(); } catch { }
        added = LoadAdded();
        hollowExe = LoadHollowPath();
        hollowAdded = File.Exists(Path.Combine(ConfigDirectory(), "hollowknight.added"));
        rhythmExe = LoadRhythmPath();
        rhythmAdded = File.Exists(Path.Combine(ConfigDirectory(), "rhythmdoctor.added")) || RhythmDoctorMod.Exists(rhythmExe);
        stardewExe = LoadStardewPath();
        stardewAdded = File.Exists(Path.Combine(ConfigDirectory(), "stardew.added")) || StardewMod.InstalledVersion(stardewExe) != "0.0.0";
        nineSolsExe = LoadNineSolsPath();
        nineSolsAdded = File.Exists(Path.Combine(ConfigDirectory(), "ninesols.added")) || NineSolsMod.InstalledVersion(nineSolsExe) != "0.0.0";
        Refresh();
        if (hollowAdded && HollowReady()) CreateHollowShortcuts();
        ShowLibrary();
        window.ContentRendered += (s, e) => CheckUpdates(false);
        app.Run(window);
    }

    private static T Find<T>(string name) where T : class
    {
        T control = window.FindName(name) as T;
        if (control == null) throw new InvalidOperationException("Elemento visual ausente: " + name);
        return control;
    }

    private static void LoadArtwork()
    {
        var battleblock = Artwork("BattleBlock-hero.jpg");
        Find<Image>("ExploreCover").Source = battleblock;
        Find<Image>("LibraryCover").Source = battleblock;
        Find<Image>("GalleryBattleCover").Source = Artwork("BattleBlock-portrait.jpg");
        var hollow = Artwork("HollowKnight-hero.jpg");
        Find<Image>("ExploreHollowHero").Source = hollow;
        Find<Image>("HollowLibraryCover").Source = hollow;
        Find<Image>("GalleryHollowCover").Source = Artwork("HollowKnight-portrait.jpg");
        var rhythm = Artwork("RhythmDoctor-header.jpg");
        Find<Image>("ExploreRhythmCover").Source = rhythm;
        Find<Image>("RhythmLibraryCover").Source = rhythm;
        Find<Image>("GalleryRhythmCover").Source = Artwork("RhythmDoctor-portrait.jpg");
        Find<Image>("ExploreStardewHero").Source = Artwork("Stardew-hero.jpg");
        Find<Image>("StardewLibraryCover").Source = Artwork("Stardew-hero.jpg");
        Find<Image>("GalleryStardewCover").Source = Artwork("Stardew-portrait.jpg");
        Find<Image>("ExploreNineSolsCover").Source = Artwork("NineSols-hero.jpg");
        Find<Image>("NineSolsLibraryCover").Source = Artwork("NineSols-hero.jpg");
        Find<Image>("GalleryNineSolsCover").Source = Artwork("NineSols-portrait.jpg");
    }

    private static BitmapImage Artwork(string resource)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
        {
            if (stream == null) throw new InvalidOperationException("Arte não encontrada: " + resource);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
    }

    private static void SaveBundledMod(string resource, string fileName, string expectedHash)
    {
        try
        {
            byte[] bytes;
            using (Stream input = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            {
                if (input == null) throw new InvalidDataException("Arquivo do mod não está incluído no app.");
                using (var memory = new MemoryStream())
                {
                    input.CopyTo(memory);
                    bytes = memory.ToArray();
                }
            }
            using (var sha = SHA256.Create())
            {
                string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
                if (!actual.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("O arquivo do mod não passou na verificação SHA-256.");
            }
            string extension = Path.GetExtension(fileName);
            var dialog = new SaveFileDialog
            {
                Title = "Baixar mod sem instalar",
                FileName = fileName,
                InitialDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
                Filter = "Arquivo do mod (*" + extension + ")|*" + extension + "|Todos os arquivos (*.*)|*.*",
                DefaultExt = extension,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(window) != true) return;
            File.WriteAllBytes(dialog.FileName, bytes);
            MessageBox.Show(window, "Arquivo salvo em:\n" + dialog.FileName + "\n\nO jogo não foi alterado.",
                "Mod baixado", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(window, ex.Message, "Baixar mod", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string ConfigDirectory()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CoopLauncher");
    }

    private static void CheckUpdates(bool manual)
    {
        updatesButton.IsEnabled = false;
        updatesStatus.Text = "Verificando versões publicadas...";
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                UpdateManifest manifest = CoopUpdates.FetchManifest();
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    updatesButton.IsEnabled = true;
                    var available = new System.Collections.Generic.List<string>();
                    bool appUpdate = CoopUpdates.IsNewer(manifest.launcherVersion, CoopUpdates.LauncherVersion) &&
                        CoopUpdates.ValidAsset(manifest.launcherUrl, manifest.launcherSha256);
                    if (appUpdate) available.Add("Coop Launcher " + manifest.launcherVersion);
                    if (HollowGameExists() && CoopUpdates.IsNewer(manifest.familyVersion,
                        CoopUpdates.FamilyVersion(Path.GetDirectoryName(hollowExe)))) available.Add("Hollow Knight: Family Coop " + manifest.familyVersion);
                    if (!String.IsNullOrWhiteSpace(selectedExe) && File.Exists(selectedExe) &&
                        (state == ModState.Original || state == ModState.Installed) &&
                        !BattleBlockMod.LatestInstalled(selectedExe)) available.Add("BattleBlock: mod " + manifest.battleVersion);
                    if (RhythmDoctorMod.Exists(rhythmExe) && CoopUpdates.IsNewer(manifest.rhythmVersion,
                        RhythmDoctorMod.InstalledVersion(rhythmExe))) available.Add("Rhythm Doctor: mod " + manifest.rhythmVersion);
                    if (StardewMod.Exists(stardewExe) && CoopUpdates.IsNewer(manifest.stardewVersion,
                        StardewMod.InstalledVersion(stardewExe))) available.Add("Stardew Valley: pacote " + manifest.stardewVersion);
                    if (NineSolsMod.Exists(nineSolsExe) && CoopUpdates.IsNewer(manifest.nineSolsVersion,
                        NineSolsMod.InstalledVersion(nineSolsExe))) available.Add("Nine Sols: mod " + manifest.nineSolsVersion);
                    bool anyGame = HollowGameExists() || (state == ModState.Original || state == ModState.Installed) ||
                        RhythmDoctorMod.Exists(rhythmExe) || StardewMod.Exists(stardewExe) || NineSolsMod.Exists(nineSolsExe);
                    updatesStatus.Text = available.Count == 0 ? (anyGame ? "Tudo atualizado" : "Localize um jogo para verificar mods") :
                        available.Count + " atualização(ões) disponível(is)";
                    if (appUpdate && MessageBox.Show(window,
                        "Coop Launcher " + manifest.launcherVersion + " disponível. Atualizar o app agora?",
                        "Atualização do app", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        InstallUpdate(() => CoopUpdates.UpdateLauncher(manifest));
                        return;
                    }
                    if (manual) MessageBox.Show(window,
                        available.Count == 0 ? (anyGame ? "Nenhuma versão nova publicada. Para reparar um mod, abra o jogo e clique Atualizar mod." :
                            "Nenhum jogo localizado. Abra uma capa na biblioteca, localize o executável e use Atualizar mod.") :
                            String.Join("\n", available.ToArray()) + "\n\nAbra o jogo na biblioteca e clique Atualizar mod para aplicar ou reparar.",
                        "Atualizações", MessageBoxButton.OK, MessageBoxImage.Information);
                }));
            }
            catch (Exception ex)
            {
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    updatesButton.IsEnabled = true;
                    updatesStatus.Text = "Falha ao consultar versões";
                    if (manual) MessageBox.Show(window, ex.Message, "Atualizações", MessageBoxButton.OK, MessageBoxImage.Warning);
                }));
            }
        });
    }
    private static void InstallUpdate(Action action, string successMessage = null)
    {
        updatesStatus.Text = "Baixando e verificando...";
        updatesButton.IsEnabled = false;
        hollowUpdateButton.IsEnabled = false;
        battleUpdateButton.IsEnabled = false;
        rhythmUpdateButton.IsEnabled = false;
        stardewUpdateButton.IsEnabled = false;
        Find<Button>("NineSolsUpdateButton").IsEnabled = false;
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                action();
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    updatesStatus.Text = "Atualização instalada";
                    updatesButton.IsEnabled = true;
                    hollowUpdateButton.IsEnabled = true;
                    battleUpdateButton.IsEnabled = true;
                    rhythmUpdateButton.IsEnabled = true;
                    stardewUpdateButton.IsEnabled = true;
                    Find<Button>("NineSolsUpdateButton").IsEnabled = true;
                    Refresh();
                    MessageBox.Show(window, successMessage ?? "Pacote instalado. Abra o jogo para usar a versão nova.", "Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                }));
            }
            catch (Exception ex)
            {
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    updatesButton.IsEnabled = true;
                    hollowUpdateButton.IsEnabled = true;
                    battleUpdateButton.IsEnabled = true;
                    rhythmUpdateButton.IsEnabled = true;
                    stardewUpdateButton.IsEnabled = true;
                    Find<Button>("NineSolsUpdateButton").IsEnabled = true;
                    updatesStatus.Text = "Falha na atualização";
                    if (selectedGame == "ninesols")
                    {
                        Find<TextBlock>("NineSolsStatus").Text = "Falha ao instalar: " + ex.Message;
                        Find<Button>("NineSolsPrimaryButton").IsEnabled = true;
                    }
                    MessageBox.Show(window, ex.Message, "Atualização", MessageBoxButton.OK, MessageBoxImage.Warning);
                }));
            }
        });
    }

    private static string LoadSavedPath()
    {
        string path = Path.Combine(ConfigDirectory(), "battleblock.path");
        try { return File.Exists(path) ? File.ReadAllText(path).Trim() : null; }
        catch { return null; }
    }

    private static bool LoadAdded()
    {
        try { return File.Exists(Path.Combine(ConfigDirectory(), "battleblock.added")); }
        catch { return false; }
    }

    private static string LoadHollowPath()
    {
        string saved = Path.Combine(ConfigDirectory(), "hollowknight.path");
        try
        {
            string path = File.Exists(saved) ? File.ReadAllText(saved).Trim() : null;
            if (HollowGameExists(path)) return path;
        }
        catch { }
        string known = @"C:\Games\Hollow Knight - SteamGG.NET\Hollow Knight - SteamGG.NET\hollow_knight.exe";
        return HollowGameExists(known) ? known : null;
    }

    private static bool HollowGameExists(string exe = null)
    {
        exe = exe ?? hollowExe;
        return !string.IsNullOrEmpty(exe) && File.Exists(exe) &&
            string.Equals(Path.GetFileName(exe), "hollow_knight.exe", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HollowReady(string exe = null)
    {
        exe = exe ?? hollowExe;
        if (!HollowGameExists(exe)) return false;
        string folder = Path.GetDirectoryName(exe);
        return File.Exists(Path.Combine(folder, "Escolher-Hollow-Knight.ps1")) &&
            File.Exists(Path.Combine(folder, "Adicionar-Skin.cmd")) &&
            File.Exists(Path.Combine(folder, "CoopProfiles", "family", "HollowKnightLocal8.dll")) &&
            File.Exists(Path.Combine(folder, "CoopProfiles", "original", "Assembly-CSharp.dll")) &&
            File.Exists(Path.Combine(folder, "CoopProfiles", "original", "TeamCherry.Localization.dll")) &&
            Directory.Exists(Path.Combine(folder, "CoopProfiles", "api"));
    }

    private static bool HollowModPresent()
    {
        if (!HollowGameExists()) return false;
        string folder = Path.GetDirectoryName(hollowExe);
        return File.Exists(Path.Combine(folder, "CoopProfiles", "family", "HollowKnightLocal8.dll")) || HollowActiveModPresent();
    }

    private static bool HollowActiveModPresent()
    {
        return HollowGameExists() && File.Exists(Path.Combine(Path.GetDirectoryName(hollowExe),
            "hollow_knight_Data", "Managed", "Mods", "HollowKnightLocal8", "HollowKnightLocal8.dll"));
    }

    private static void AddHollowToLibrary()
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory());
            File.WriteAllText(Path.Combine(ConfigDirectory(), "hollowknight.added"), "1");
            hollowAdded = true;
            if (HollowGameExists()) CreateHollowShortcuts();
            Refresh();
            ShowLibrary();
            SelectGame("hollow");
            if (HollowGameExists() && !HollowModPresent())
                InstallUpdate(() => CoopUpdates.InstallFamilyBundled(Path.GetDirectoryName(hollowExe)));
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void ChooseHollow()
    {
        var dialog = new OpenFileDialog { Title = "Escolha hollow_knight.exe", Filter = "Hollow Knight (hollow_knight.exe)|hollow_knight.exe|Executáveis (*.exe)|*.exe" };
        if (dialog.ShowDialog(window) != true) return;
        hollowExe = dialog.FileName;
        if (HollowGameExists())
        {
            Directory.CreateDirectory(ConfigDirectory());
            File.WriteAllText(Path.Combine(ConfigDirectory(), "hollowknight.path"), hollowExe);
            if (hollowAdded) CreateHollowShortcuts();
        }
        Refresh();
    }

    private static void RefreshHollow()
    {
        bool ready = HollowReady();
        bool modPresent = HollowModPresent();
        bool gameExists = HollowGameExists();
        string familyVersion = gameExists ? CoopUpdates.FamilyVersion(Path.GetDirectoryName(hollowExe)) : "0.0.0";
        hollowLibraryGame.Visibility = selectedGame == "hollow" ? Visibility.Visible : Visibility.Collapsed;
        hollowAddButton.Content = hollowAdded ? "Abrir na biblioteca" : "＋  Adicionar à biblioteca";
        hollowGamePath.Text = string.IsNullOrEmpty(hollowExe) ? "Jogo ainda não escolhido" : hollowExe;
        bool playable = familyVersion != "0.0.0" && (ready || HollowActiveModPresent());
        hollowPrimaryButton.Content = playable ? "▶  Jogar com Family Coop" : "Instalar Family Coop";
        hollowPrimaryButton.IsEnabled = true;
        if (!gameExists) hollowPrimaryButton.Content = "Localizar jogo";
        hollowUpdateButton.Content = modPresent ? "↻  Atualizar Family Coop" : "↓  Instalar mod incluído";
        hollowOriginalButton.IsEnabled = true;
        Find<Button>("HollowChooseButton").Visibility = gameExists ? Visibility.Visible : Visibility.Collapsed;
        hollowSkinButton.IsEnabled = ready;
        hollowStatusTitle.Text = modPresent ? "Mod encontrado" : gameExists ? "Jogo original disponível" : "Localize o jogo";
        hollowStatusDetail.Text = ready ? "Family Coop e jogo original disponíveis." : modPresent ? "Mod encontrado. Use Atualizar Family Coop para instalar nossa versão." : gameExists ? "Você já pode jogar sem mod. Family Coop ainda não está instalado." : "Escolha o executável do Hollow Knight.";
        hollowModBadge.Text = modPresent ? (familyVersion == "0.0.0" ? "MOD ENCONTRADO · ATUALIZE" : "MOD INSTALADO · V" + familyVersion) : "MOD DISPONÍVEL";
    }

    private static void HollowPrimaryAction()
    {
        if (!HollowGameExists()) ChooseHollow();
        if (!HollowGameExists()) return;
        if (CoopUpdates.FamilyVersion(Path.GetDirectoryName(hollowExe)) == "0.0.0" ||
            (!HollowReady() && !HollowActiveModPresent()))
        {
            InstallUpdate(() => CoopUpdates.InstallFamilyBundled(Path.GetDirectoryName(hollowExe)));
            return;
        }
        LaunchHollow("family");
    }

    private static void HollowModAction()
    {
        if (!HollowGameExists()) ChooseHollow();
        if (!HollowGameExists()) return;
        string selected = hollowExe;
        InstallUpdate(() => CoopUpdates.InstallFamilyFull(CoopUpdates.FetchManifest(), Path.GetDirectoryName(selected)),
            "Family Coop atualizado em " + selected + ". Abra o jogo com Family Coop para confirmar o carregamento.");
    }

    private static void LaunchHollow(string mode)
    {
        try
        {
            if (!HollowGameExists()) { ChooseHollow(); return; }
            if (mode == "family" && CoopUpdates.FamilyVersion(Path.GetDirectoryName(hollowExe)) == "0.0.0")
                throw new InvalidOperationException("Use Atualizar Family Coop para instalar nossa versão do mod.");
            if (mode == "original" && !HollowReady())
            {
                string managed = Path.Combine(Path.GetDirectoryName(hollowExe), "hollow_knight_Data", "Managed");
                if (HollowActiveModPresent() || File.Exists(Path.Combine(managed, "MMHOOK_Assembly-CSharp.dll")))
                    throw new InvalidOperationException("Não há backup original completo para desativar o Family Coop. Restaure os arquivos originais do jogo e localize o executável novamente.");
                Process.Start(new ProcessStartInfo(hollowExe) { WorkingDirectory = Path.GetDirectoryName(hollowExe), UseShellExecute = true });
                return;
            }
            if (!HollowReady())
            {
                if (mode == "family" && HollowActiveModPresent() && CoopUpdates.FamilyVersion(Path.GetDirectoryName(hollowExe)) != "0.0.0")
                {
                    Process.Start(new ProcessStartInfo(hollowExe) { WorkingDirectory = Path.GetDirectoryName(hollowExe) });
                    return;
                }
                throw new InvalidOperationException("Instale o Family Coop para jogar neste modo.");
            }
            string script = Path.Combine(Path.GetDirectoryName(hollowExe), "Escolher-Hollow-Knight.ps1");
            var start = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -STA -File \"" + script + "\" -Mode " + mode);
            start.WorkingDirectory = Path.GetDirectoryName(hollowExe);
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardError = true;
            using (Process process = Process.Start(start))
            {
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException("Não foi possível ativar o modo escolhido. " + error.Trim());
            }
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Hollow Knight", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void AddHollowSkin()
    {
        try
        {
            if (!HollowReady()) { ChooseHollow(); return; }
            Process.Start(new ProcessStartInfo(Path.Combine(Path.GetDirectoryName(hollowExe), "Adicionar-Skin.cmd"))
            { WorkingDirectory = Path.GetDirectoryName(hollowExe), UseShellExecute = true });
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Adicionar skin", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void CreateShortcut(string destination, string target, string arguments, string icon, string description)
    {
        Type type = Type.GetTypeFromProgID("WScript.Shell");
        if (type == null) throw new InvalidOperationException("Windows Script Host indisponível para criar atalhos.");
        object shell = Activator.CreateInstance(type);
        object shortcut = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { destination });
        Type linkType = shortcut.GetType();
        linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
        linkType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
        linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(icon) });
        linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { icon + ",0" });
        linkType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
        linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, new object[0]);
    }

    private static void CreateHollowShortcuts()
    {
        if (!HollowReady()) return;
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string folder = Path.GetDirectoryName(hollowExe);
        string selector = Path.Combine(folder, "Escolher-Hollow-Knight.ps1");
        CreateShortcut(Path.Combine(desktop, "Hollow Knight - Family Coop.lnk"), "powershell.exe",
            "-NoProfile -ExecutionPolicy Bypass -STA -File \"" + selector + "\" -Mode family", hollowExe,
            "Abrir Hollow Knight com nosso Family Coop");
        CreateShortcut(Path.Combine(desktop, "Adicionar skin - Hollow Knight.lnk"),
            Path.Combine(folder, "Adicionar-Skin.cmd"), "", hollowExe, "Instalar skin no Family Coop");
    }

    private static string DefaultSteamPath()
    {
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Steam", "steamapps", "common", "BattleBlock Theater", BattleBlockMod.ExecutableName);
        return File.Exists(path) ? path : null;
    }

    private static void AddToLibrary()
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory());
            File.WriteAllText(Path.Combine(ConfigDirectory(), "battleblock.added"), "1");
            added = true;
            Refresh();
            ShowLibrary();
            SelectGame("battle");
            if (state == ModState.Original) InstallUpdate(() => BattleBlockMod.Install(selectedExe));
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void ShowExplore()
    {
        explorePage.Visibility = Visibility.Visible;
        libraryPage.Visibility = Visibility.Collapsed;
        explorePage.ScrollToTop();
        exploreNav.Background = Brush("#34422E");
        exploreNav.Foreground = Brush("#C9F06E");
        libraryNav.Background = Brushes.Transparent;
        libraryNav.Foreground = Brush("#F1EDFA");
    }

    private static string LoadStardewPath()
    {
        string saved = Path.Combine(ConfigDirectory(), "stardew.path");
        try
        {
            if (File.Exists(saved))
            {
                string path = File.ReadAllText(saved).Trim();
                if (StardewMod.Exists(path)) return path;
            }
        }
        catch { }
        return StardewMod.FindInstalledGame();
    }

    private static void ChooseStardew()
    {
        var dialog = new OpenFileDialog { Title = "Escolha Stardew Valley.exe", Filter = "Stardew Valley (Stardew Valley.exe)|Stardew Valley.exe|Executáveis (*.exe)|*.exe" };
        if (dialog.ShowDialog(window) != true) return;
        if (!StardewMod.Exists(dialog.FileName))
        {
            MessageBox.Show(window, "Selecione Stardew Valley.exe da pasta onde o jogo está instalado.", "Stardew Valley", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        stardewExe = dialog.FileName;
        Directory.CreateDirectory(ConfigDirectory());
        File.WriteAllText(Path.Combine(ConfigDirectory(), "stardew.path"), stardewExe);
        File.WriteAllText(Path.Combine(ConfigDirectory(), "stardew.added"), "1");
        stardewAdded = true;
        Refresh();
    }

    private static void AddStardewToLibrary()
    {
        Directory.CreateDirectory(ConfigDirectory());
        File.WriteAllText(Path.Combine(ConfigDirectory(), "stardew.added"), "1");
        stardewAdded = true;
        if (!StardewMod.Exists(stardewExe)) stardewExe = StardewMod.FindInstalledGame();
        Refresh();
        ShowLibrary();
        SelectGame("stardew");
        if (StardewMod.InstalledVersion(stardewExe) == "0.0.0")
        {
            if (StardewMod.Exists(stardewExe)) InstallUpdate(() => StardewMod.InstallBundled(stardewExe));
        }
    }

    private static void RefreshStardew()
    {
        bool found = StardewMod.Exists(stardewExe);
        string version = StardewMod.InstalledVersion(stardewExe);
        stardewLibraryGame.Visibility = selectedGame == "stardew" ? Visibility.Visible : Visibility.Collapsed;
        Find<Button>("StardewAddButton").Content = stardewAdded ? "Abrir na biblioteca" : "＋  Adicionar à biblioteca";
        stardewGamePath.Text = found ? stardewExe : "Jogo ainda não localizado";
        stardewStatus.Text = !found ? "Localize o jogo para instalar Vale em Equipe." :
            version == "0.0.0" ? "Pacote disponível: Robin, cavalo, pausa, ferramentas e informações." :
            "Pacote v" + version + " instalado. Abra com mod ou atualize aqui.";
        stardewPrimaryButton.Content = !found ? "Localizar jogo" : version == "0.0.0" ? "↓  Instalar pacote" : "▶  Jogar com Vale em Equipe";
        stardewPrimaryButton.IsEnabled = true;
        stardewOriginalButton.IsEnabled = true;
        stardewUpdateButton.IsEnabled = true;
        Find<Button>("StardewChooseButton").Visibility = found ? Visibility.Visible : Visibility.Collapsed;
        Find<Button>("StardewChooseButton").Content = "Trocar executável";
    }

    private static void StardewPrimaryAction()
    {
        if (!StardewMod.Exists(stardewExe)) ChooseStardew();
        if (!StardewMod.Exists(stardewExe)) return;
        if (StardewMod.InstalledVersion(stardewExe) == "0.0.0")
            InstallUpdate(() => StardewMod.InstallBundled(stardewExe));
        else LaunchStardew(true);
    }

    private static void LaunchStardew(bool withMods)
    {
        if (!StardewMod.Exists(stardewExe)) ChooseStardew();
        if (!StardewMod.Exists(stardewExe)) return;
        try { StardewMod.Launch(stardewExe, withMods); }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Stardew Valley", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void StardewUpdateAction()
    {
        if (!StardewMod.Exists(stardewExe)) ChooseStardew();
        if (!StardewMod.Exists(stardewExe)) return;
        string selected = stardewExe;
        InstallUpdate(() => CoopUpdates.UpdateStardew(CoopUpdates.FetchManifest(), selected),
            "Vale em Equipe atualizado em " + selected + ". Abra o jogo com mod para conferir.");
    }

    private static string LoadNineSolsPath()
    {
        var saved = Path.Combine(ConfigDirectory(), "ninesols.path");
        try
        {
            if (File.Exists(saved))
            {
                var path = File.ReadAllText(saved).Trim();
                if (!String.IsNullOrWhiteSpace(path)) return path;
            }
        }
        catch { }
        return NineSolsMod.FindInstalledGame();
    }

    private static void SaveNineSolsPath(string path)
    {
        nineSolsExe = path;
        Directory.CreateDirectory(ConfigDirectory());
        File.WriteAllText(Path.Combine(ConfigDirectory(), "ninesols.path"), path);
        File.WriteAllText(Path.Combine(ConfigDirectory(), "ninesols.added"), "1");
        nineSolsAdded = true;
    }

    private static bool RecoverNineSolsPath()
    {
        if (NineSolsMod.Exists(nineSolsExe)) return true;
        string running = NineSolsMod.RunningExecutable();
        if (NineSolsMod.Exists(running))
        {
            SaveNineSolsPath(running);
            Refresh();
            return true;
        }
        if (!String.IsNullOrWhiteSpace(nineSolsExe)) return false;
        string detected = NineSolsMod.FindInstalledGame();
        if (NineSolsMod.Exists(detected))
        {
            SaveNineSolsPath(detected);
            Refresh();
            return true;
        }
        return false;
    }

    private static void ChooseNineSols(bool autoInstall = true)
    {
        var dialog = new OpenFileDialog { Title = "Escolha NineSols.exe", Filter = "Nine Sols (NineSols.exe)|NineSols.exe|Executáveis (*.exe)|*.exe" };
        if (dialog.ShowDialog(window) != true) return;
        if (!NineSolsMod.IsSelectedExecutable(dialog.FileName))
        {
            MessageBox.Show(window, "Selecione NineSols.exe da pasta do jogo.", "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        SaveNineSolsPath(dialog.FileName);
        Refresh();
        if (!NineSolsMod.Exists(nineSolsExe))
        {
            MessageBox.Show(window, NineSolsMod.ExplainInvalidPath(nineSolsExe), "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (autoInstall && (NineSolsMod.InstalledVersion(nineSolsExe) != NineSolsMod.Version ||
            !NineSolsMod.LoadedSuccessfully(nineSolsExe))
        )
            NineSolsInstall();
    }

    private static void AddNineSolsToLibrary()
    {
        Directory.CreateDirectory(ConfigDirectory());
        File.WriteAllText(Path.Combine(ConfigDirectory(), "ninesols.added"), "1");
        nineSolsAdded = true;
        if (String.IsNullOrWhiteSpace(nineSolsExe)) nineSolsExe = NineSolsMod.FindInstalledGame();
        Refresh();
        ShowLibrary();
        SelectGame("ninesols");
        if (NineSolsMod.Exists(nineSolsExe) && NineSolsMod.InstalledVersion(nineSolsExe) == "0.0.0")
            NineSolsInstall();
    }

    private static void RefreshNineSols()
    {
        bool found = NineSolsMod.Exists(nineSolsExe);
        string version = NineSolsMod.InstalledVersion(nineSolsExe);
        nineSolsLibraryGame.Visibility = selectedGame == "ninesols" ? Visibility.Visible : Visibility.Collapsed;
        Find<Button>("NineSolsAddButton").Content = nineSolsAdded ? "Abrir na biblioteca" : "＋  Adicionar à biblioteca";
        Find<TextBlock>("NineSolsGamePath").Text = String.IsNullOrWhiteSpace(nineSolsExe) ? "Jogo ainda não localizado" : nineSolsExe;
        Find<TextBlock>("NineSolsStatus").Text = !found ? NineSolsMod.ExplainInvalidPath(nineSolsExe) :
            version == "0.0.0" ? "Jogo encontrado. Instale o mod para entrar com o segundo controle." :
            NineSolsMod.LoadedSuccessfully(nineSolsExe) ? "Mod carregado pelo jogo. Dois controles prontos." :
            NineSolsMod.PluginLoaded(nineSolsExe) ? "Plugin carregado. Entre na partida para ativar o cooperativo." :
            NineSolsMod.AlternativeLoaderActive(nineSolsExe) ?
                "Arquivos presentes, mas o mod não carregou nesta instalação. Copie o diagnóstico para investigar." :
                "Arquivos instalados, mas o carregamento ainda não foi confirmado. Abra o jogo pelo botão Jogar em dupla.";
        Find<Button>("NineSolsPrimaryButton").Content = !found ? "Localizar e instalar" :
            version == "0.0.0" || version == "outra versão" ? "↓  Instalar mod" : "▶  Jogar em dupla";
        Find<Button>("NineSolsOriginalButton").IsEnabled = true;
        Find<Button>("NineSolsPrimaryButton").IsEnabled = true;
        Find<Button>("NineSolsUpdateButton").IsEnabled = true;
        Find<Button>("NineSolsChooseButton").Visibility = found ? Visibility.Visible : Visibility.Collapsed;
        Find<Button>("NineSolsChooseButton").Content = !String.IsNullOrWhiteSpace(nineSolsExe) ? "Trocar executável" : "Localizar e instalar";
    }

    private static void NineSolsInstall()
    {
        if (!RecoverNineSolsPath())
        {
            if (String.IsNullOrWhiteSpace(nineSolsExe)) { ChooseNineSols(); return; }
            Find<TextBlock>("NineSolsStatus").Text = NineSolsMod.ExplainInvalidPath(nineSolsExe);
            return;
        }
        string selected = nineSolsExe;
        Find<TextBlock>("NineSolsStatus").Text = "Instalando BepInEx e o mod nesta pasta...";
        Find<Button>("NineSolsPrimaryButton").IsEnabled = false;
        InstallUpdate(() => NineSolsMod.InstallBundled(selected));
    }

    private static void NineSolsUpdateAction()
    {
        if (!RecoverNineSolsPath())
        {
            if (!String.IsNullOrWhiteSpace(nineSolsExe))
                MessageBox.Show(window, NineSolsMod.ExplainInvalidPath(nineSolsExe), "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Warning);
            ChooseNineSols(false);
            if (NineSolsMod.Exists(nineSolsExe)) { NineSolsUpdateAction(); return; }
            Find<TextBlock>("NineSolsStatus").Text = NineSolsMod.ExplainInvalidPath(nineSolsExe);
            return;
        }
        string selected = nineSolsExe;
        bool alternative = NineSolsMod.WillUseAlternativeLoader(selected);
        Find<TextBlock>("NineSolsStatus").Text = "Baixando e verificando a versão publicada do mod...";
        InstallUpdate(() =>
        {
            UpdateManifest manifest = CoopUpdates.FetchManifest();
            if (!CoopUpdates.ValidAsset(manifest.nineSolsUrl, manifest.nineSolsSha256))
                throw new InvalidDataException("O servidor não publicou um pacote válido do Nine Sols.");
            CoopUpdates.UpdateNineSols(manifest, selected);
        }, (alternative ? "Arquivos do carregador alternativo version.dll instalados; carregamento ainda não confirmado. " : "") +
            "Arquivos atualizados em " + selected + ". Agora abra por Jogar em dupla para verificar se o mod carregou.");
    }

    private static void CopyNineSolsDiagnostic()
    {
        try
        {
            string report = NineSolsMod.DiagnosticReport(nineSolsExe);
            Clipboard.SetText(report);
            MessageBox.Show(window, "Diagnóstico copiado. Cole o texto na conversa para identificar por que o mod não carregou.\n\n" + report,
                "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void SaveNineSolsRuntimeDiagnostic(string exe)
    {
        try
        {
            string snapshot = NineSolsMod.RuntimeDiagnostic(exe);
            if (!snapshot.Contains("Processo: ")) return;
            Directory.CreateDirectory(ConfigDirectory());
            File.WriteAllText(Path.Combine(ConfigDirectory(), "ninesols.runtime.txt"), snapshot);
        }
        catch { }
    }

    private static void NineSolsPrimaryAction()
    {
        if (!NineSolsMod.Exists(nineSolsExe))
        {
            ChooseNineSols();
            return;
        }
        if (NineSolsMod.InstalledVersion(nineSolsExe) == "0.0.0" ||
            NineSolsMod.InstalledVersion(nineSolsExe) == "outra versão") NineSolsInstall();
        else LaunchNineSols(true);
    }

    private static void LaunchNineSols(bool withMod)
    {
        if (!NineSolsMod.Exists(nineSolsExe))
        {
            if (!String.IsNullOrWhiteSpace(nineSolsExe))
                MessageBox.Show(window, NineSolsMod.ExplainInvalidPath(nineSolsExe), "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Warning);
            ChooseNineSols(false);
            if (!NineSolsMod.Exists(nineSolsExe)) return;
        }
        try
        {
            DateTime startedUtc = DateTime.UtcNow;
            NineSolsMod.Launch(nineSolsExe, withMod);
            if (withMod)
            {
                string selected = nineSolsExe;
                Directory.CreateDirectory(ConfigDirectory());
                File.WriteAllText(Path.Combine(ConfigDirectory(), "ninesols.runtime.txt"),
                    "Executável: " + selected + Environment.NewLine + "Aguardando captura durante a execução.");
                var checkTask = System.Threading.Tasks.Task.Run(async () =>
                {
                    await System.Threading.Tasks.Task.Delay(5000);
                    SaveNineSolsRuntimeDiagnostic(selected);
                    await System.Threading.Tasks.Task.Delay(15000);
                    SaveNineSolsRuntimeDiagnostic(selected);
                    await System.Threading.Tasks.Task.Delay(10000);
                    var uiCheck = window.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!String.Equals(selected, nineSolsExe, StringComparison.OrdinalIgnoreCase)) return;
                        RefreshNineSols();
                        if (NineSolsMod.LoadedSince(selected, startedUtc)) return;
                        string running = NineSolsMod.RunningExecutable();
                        if (NineSolsMod.Exists(running) &&
                            !NineSolsMod.SameInstallation(selected, running))
                        {
                            SaveNineSolsPath(running);
                            Refresh();
                            MessageBox.Show(window,
                                "O jogo aberto está em outra pasta. Corrigi o caminho do launcher para:\n" + running +
                                "\n\nFeche o jogo e clique Atualizar mod. Depois abra por Jogar em dupla.",
                                "Nine Sols: caminho corrigido", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        string log = Path.Combine(Path.GetDirectoryName(selected), "BepInEx", "LogOutput.log");
                        MessageBox.Show(window,
                            (File.Exists(log) ? "O BepInEx criou um log, mas o plugin não inicializou." :
                                "O BepInEx não criou um log nesta instalação.") +
                            "\n\nExecutável escolhido: " + selected +
                            (String.IsNullOrEmpty(running) ? "" : "\nJogo em execução: " + running) +
                            (NineSolsMod.AlternativeLoaderActive(selected)
                                ? "\n\nO carregador alternativo também não iniciou. Clique Copiar diagnóstico e envie o texto com os módulos carregados."
                                : "\n\nFeche o jogo e clique Atualizar mod para tentar o carregador alternativo. Se continuar, clique Copiar diagnóstico e envie o texto."),
                            "Nine Sols: mod não carregado", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }));
                });
            }
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Nine Sols", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void ShowLibrary()
    {
        selectedGame = null;
        Find<FrameworkElement>("LibraryOverview").Visibility = Visibility.Visible;
        Find<FrameworkElement>("GameDetailPanel").Visibility = Visibility.Collapsed;
        explorePage.Visibility = Visibility.Collapsed;
        libraryPage.Visibility = Visibility.Visible;
        libraryPage.ScrollToTop();
        libraryNav.Background = Brush("#34422E");
        libraryNav.Foreground = Brush("#C9F06E");
        exploreNav.Background = Brushes.Transparent;
        exploreNav.Foreground = Brush("#F1EDFA");
    }

    private static void SelectGame(string game)
    {
        selectedGame = game;
        if (game == "stardew" && !StardewMod.Exists(stardewExe)) stardewExe = StardewMod.FindInstalledGame();
        if (game == "ninesols" && String.IsNullOrWhiteSpace(nineSolsExe)) nineSolsExe = NineSolsMod.FindInstalledGame();
        Find<FrameworkElement>("LibraryOverview").Visibility = Visibility.Collapsed;
        Find<FrameworkElement>("GameDetailPanel").Visibility = Visibility.Visible;
        string title = game == "hollow" ? "Hollow Knight" : game == "battle" ? "BattleBlock Theater" :
            game == "rhythm" ? "Rhythm Doctor" : game == "ninesols" ? "Nine Sols" : "Stardew Valley";
        string subtitle = game == "hollow" ? "Family Coop · jogo, mod e skins" :
            game == "battle" ? "Campanha cooperativa · jogo e mod" :
            game == "rhythm" ? "Pulso em Equipe · jogo e mod" :
            game == "ninesols" ? "Coop local · dois jogadores" : "Vale em Equipe · jogo e pacote coop";
        Find<TextBlock>("GameDetailTitle").Text = title;
        Find<TextBlock>("GameDetailSubtitle").Text = subtitle;
        libraryGame.Visibility = game == "battle" ? Visibility.Visible : Visibility.Collapsed;
        hollowLibraryGame.Visibility = game == "hollow" ? Visibility.Visible : Visibility.Collapsed;
        rhythmLibraryGame.Visibility = game == "rhythm" ? Visibility.Visible : Visibility.Collapsed;
        stardewLibraryGame.Visibility = game == "stardew" ? Visibility.Visible : Visibility.Collapsed;
        nineSolsLibraryGame.Visibility = game == "ninesols" ? Visibility.Visible : Visibility.Collapsed;
        Find<Image>("GameHeroImage").Source = game == "hollow" ? Artwork("HollowKnight-hero.jpg") :
            game == "battle" ? Artwork("BattleBlock-hero.jpg") :
            game == "rhythm" ? Artwork("RhythmDoctor-hero.jpg") :
            game == "ninesols" ? Artwork("NineSols-hero.jpg") : Artwork("Stardew-hero.jpg");
        Find<TextBlock>("GameHeroEyebrow").Text = game == "hollow" ? "FAMILY COOP" :
            game == "battle" ? "CAMPANHA COOPERATIVA" : game == "rhythm" ? "PULSO EM EQUIPE" :
            game == "ninesols" ? "COOP LOCAL" : "VALE EM EQUIPE";
        if (game == "stardew")
        {
            RefreshStardew();
            Find<TextBlock>("GalleryStardewState").Text = StardewMod.Exists(stardewExe) ? "Jogo encontrado" : "Localizar jogo";
        }
        if (game == "ninesols") RefreshNineSols();
        libraryPage.ScrollToTop();
    }

    private static void ChooseGame()
    {
        var dialog = new OpenFileDialog { Title = "Escolha BattleBlockTheater.exe", Filter = "Executáveis (*.exe)|*.exe" };
        if (dialog.ShowDialog(window) != true) return;
        selectedExe = dialog.FileName;
        if (string.Equals(Path.GetFileName(selectedExe), BattleBlockMod.ExecutableName, StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(ConfigDirectory());
            File.WriteAllText(Path.Combine(ConfigDirectory(), "battleblock.path"), selectedExe);
        }
        Refresh();
    }

    private static void Refresh()
    {
        try { state = BattleBlockMod.Check(selectedExe); }
        catch { state = ModState.Unsupported; }
        emptyLibrary.Visibility = Visibility.Collapsed;
        libraryGame.Visibility = selectedGame == "battle" ? Visibility.Visible : Visibility.Collapsed;
        Find<FrameworkElement>("GalleryBattle").Visibility = Visibility.Visible;
        Find<FrameworkElement>("GalleryHollow").Visibility = Visibility.Visible;
        Find<FrameworkElement>("GalleryStardew").Visibility = Visibility.Visible;
        Find<FrameworkElement>("GalleryRhythm").Visibility = Visibility.Visible;
        Find<FrameworkElement>("GalleryNineSols").Visibility = Visibility.Visible;
        addButton.Content = added ? "Abrir na biblioteca" : "＋  Adicionar à biblioteca";
        Find<TextBlock>("GalleryBattleState").Text = state == ModState.Installed ? "Mod instalado" : state == ModState.Original ? "Jogo encontrado" : "Localizar jogo";
        Find<TextBlock>("GalleryHollowState").Text = HollowGameExists() ? "Jogo encontrado" : "Localizar jogo";
        Find<TextBlock>("GalleryRhythmState").Text = RhythmDoctorMod.Exists(rhythmExe) ? "Jogo encontrado" : "Localizar jogo";
        Find<TextBlock>("GalleryStardewState").Text = StardewMod.Exists(stardewExe) ? "Jogo encontrado" : "Localizar jogo";
        Find<TextBlock>("GalleryNineSolsState").Text = NineSolsMod.Exists(nineSolsExe) ? "Jogo encontrado" : "Localizar jogo";
        gamePath.Text = string.IsNullOrEmpty(selectedExe) ? "Executável ainda não escolhido" : selectedExe;
        battleModVersion.Text = state == ModState.Installed ? "Mod v" + CoopUpdates.BattleVersion() + " ativo" : "Campanha coop local";
        restore.Visibility = state == ModState.Installed ? Visibility.Visible : Visibility.Collapsed;
        battleOriginalButton.IsEnabled = true;
        Find<Button>("ChooseGameButton").Visibility = state == ModState.Missing || state == ModState.Unsupported ? Visibility.Collapsed : Visibility.Visible;
        switch (state)
        {
            case ModState.Installed:
                primary.Content = "▶   Jogar com nosso mod";
                statusTitle.Text = "Pronto para jogar";
                statusDetail.Text = "Mod v" + CoopUpdates.BattleVersion() + " ativo. Pronto para abrir o jogo.";
                statusDot.Fill = Brush("#80DCC1");
                break;
            case ModState.Original:
                primary.Content = "Instalar mod";
                statusTitle.Text = "Jogo encontrado";
                statusDetail.Text = "Build compatível. Instale o mod para liberar as quatro vagas.";
                statusDot.Fill = Brush("#F2B86B");
                break;
            case ModState.Unsupported:
                primary.Content = "Trocar executável";
                statusTitle.Text = "Versão não compatível";
                statusDetail.Text = "Build não compatível. SHA-256: " + BattleBlockMod.ExecutableHash(selectedExe);
                statusDot.Fill = Brush("#EA8F9B");
                break;
            default:
                primary.Content = "Escolher .exe";
                statusTitle.Text = "Escolha o jogo";
                statusDetail.Text = "Selecione BattleBlockTheater.exe da instalação do jogo.";
                statusDot.Fill = Brush("#F2B86B");
                break;
        }
        RefreshHollow();
        RefreshRhythm();
        RefreshStardew();
        RefreshNineSols();
        if (selectedGame != null) SelectGame(selectedGame);
    }

    private static string LoadRhythmPath()
    {
        string saved = Path.Combine(ConfigDirectory(), "rhythmdoctor.path");
        try
        {
            if (File.Exists(saved) && RhythmDoctorMod.Exists(File.ReadAllText(saved).Trim()))
                return File.ReadAllText(saved).Trim();
        }
        catch { }
        return RhythmDoctorMod.FindInstalledGame();
    }

    private static void AddRhythmToLibrary()
    {
        Directory.CreateDirectory(ConfigDirectory());
        File.WriteAllText(Path.Combine(ConfigDirectory(), "rhythmdoctor.added"), "1");
        rhythmAdded = true;
        if (!RhythmDoctorMod.Exists(rhythmExe)) rhythmExe = RhythmDoctorMod.FindInstalledGame();
        Refresh();
        ShowLibrary();
        SelectGame("rhythm");
        InstallBundledRhythmIfNeeded();
    }

    private static void ChooseAndInstallRhythm()
    {
        ChooseRhythm();
        if (RhythmDoctorMod.Exists(rhythmExe)) InstallBundledRhythmIfNeeded();
    }

    private static void InstallBundledRhythmIfNeeded()
    {
        if (!RhythmDoctorMod.Exists(rhythmExe)) return;
        string installed = RhythmDoctorMod.InstalledVersion(rhythmExe);
        if (installed == "0.0.0" ||
            (installed != "outra versão" && CoopUpdates.IsNewer(RhythmDoctorMod.Version, installed)))
            InstallUpdate(() => RhythmDoctorMod.InstallBundled(rhythmExe));
    }

    private static void ChooseRhythm()
    {
        var dialog = new OpenFileDialog { Title = "Escolha Rhythm Doctor.exe",
            Filter = "Rhythm Doctor|Rhythm Doctor.exe|Executáveis (*.exe)|*.exe" };
        if (dialog.ShowDialog(window) != true) return;
        if (!RhythmDoctorMod.Exists(dialog.FileName))
        {
            MessageBox.Show(window, "Selecione Rhythm Doctor.exe.", "Rhythm Doctor", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        rhythmExe = dialog.FileName;
        Directory.CreateDirectory(ConfigDirectory());
        File.WriteAllText(Path.Combine(ConfigDirectory(), "rhythmdoctor.path"), rhythmExe);
        Refresh();
    }

    private static void RefreshRhythm()
    {
        bool found = RhythmDoctorMod.Exists(rhythmExe);
        string version = found ? RhythmDoctorMod.InstalledVersion(rhythmExe) : "0.0.0";
        rhythmLibraryGame.Visibility = selectedGame == "rhythm" ? Visibility.Visible : Visibility.Collapsed;
        Find<Button>("RhythmAddButton").Content = rhythmAdded ? "Abrir na biblioteca" : "＋  Adicionar à biblioteca";
        rhythmGamePath.Text = found ? rhythmExe : "Jogo ainda não localizado";
        bool latest = version != "0.0.0" && version != "outra versão" &&
            !CoopUpdates.IsNewer(RhythmDoctorMod.Version, version);
        rhythmStatus.Text = !found ? "Localize o jogo para instalar o mod incluído." :
            latest ? "Pulso em Equipe v" + version + " instalado · pronto para jogar." :
            version == "0.0.0" ? "Jogo encontrado · instale o mod incluído." :
            "Atualização do Pulso em Equipe disponível no app.";
        rhythmPrimaryButton.Content = !found ? "Localizar jogo" :
            latest ? "▶  Jogar com mod" : "↓  Instalar mod incluído";
        rhythmOriginalButton.IsEnabled = true;
        rhythmUpdateButton.IsEnabled = true;
        Find<Button>("RhythmChooseButton").Visibility = found ? Visibility.Visible : Visibility.Collapsed;

    }

    private static void RhythmPrimaryAction()
    {
        if (!RhythmDoctorMod.Exists(rhythmExe)) ChooseRhythm();
        if (!RhythmDoctorMod.Exists(rhythmExe)) return;
        string installed = RhythmDoctorMod.InstalledVersion(rhythmExe);
        if (installed == "0.0.0" || installed == "outra versão" ||
            CoopUpdates.IsNewer(RhythmDoctorMod.Version, installed))
        {
            InstallUpdate(() => RhythmDoctorMod.InstallBundled(rhythmExe));
            return;
        }
        LaunchRhythm(true);
    }

    private static void LaunchRhythm(bool withMod)
    {
        if (!RhythmDoctorMod.Exists(rhythmExe)) ChooseRhythm();
        if (!RhythmDoctorMod.Exists(rhythmExe)) return;
        try { RhythmDoctorMod.Launch(rhythmExe, withMod); RefreshRhythm(); }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Rhythm Doctor", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static void RhythmModAction()
    {
        if (!RhythmDoctorMod.Exists(rhythmExe)) ChooseRhythm();
        if (!RhythmDoctorMod.Exists(rhythmExe)) return;
        string selected = rhythmExe;
        InstallUpdate(() => CoopUpdates.UpdateRhythm(CoopUpdates.FetchManifest(), selected),
            "Pulso em Equipe atualizado em " + selected + ". Abra o jogo com mod para conferir.");
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    private static void PrimaryAction()
    {
        try
        {
            if (state == ModState.Missing || state == ModState.Unsupported) ChooseGame();
            if (state == ModState.Missing || state == ModState.Unsupported) return;
            if (state == ModState.Original) { BattleBlockMod.Install(selectedExe); Refresh(); return; }
            if (state == ModState.Installed)
            {
                Process.Start(new ProcessStartInfo(selectedExe) { WorkingDirectory = Path.GetDirectoryName(selectedExe) });
            }
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Warning); Refresh(); }
    }

    private static void RestoreAction()
    {
        try { BattleBlockMod.Restore(selectedExe); Refresh(); }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "Coop Launcher", MessageBoxButton.OK, MessageBoxImage.Warning); Refresh(); }
    }

    private static void LaunchBattleOriginal()
    {
        try
        {
            if (String.IsNullOrWhiteSpace(selectedExe) || !File.Exists(selectedExe)) ChooseGame();
            if (String.IsNullOrWhiteSpace(selectedExe) || !File.Exists(selectedExe)) return;
            if (state == ModState.Installed) BattleBlockMod.Restore(selectedExe);
            if (BattleBlockMod.Check(selectedExe) != ModState.Original)
                throw new InvalidOperationException("O jogo original não pôde ser confirmado.");
            Refresh();
            Process.Start(new ProcessStartInfo(selectedExe) { WorkingDirectory = Path.GetDirectoryName(selectedExe), UseShellExecute = true });
        }
        catch (Exception ex) { MessageBox.Show(window, ex.Message, "BattleBlock Theater", MessageBoxButton.OK, MessageBoxImage.Warning); Refresh(); }
    }

    private static void BattleModAction()
    {
        if (String.IsNullOrWhiteSpace(selectedExe) || !File.Exists(selectedExe)) ChooseGame();
        if (String.IsNullOrWhiteSpace(selectedExe) || !File.Exists(selectedExe)) return;
        string selected = selectedExe;
        InstallUpdate(() => CoopUpdates.UpdateBattle(CoopUpdates.FetchManifest(), selected),
            "Mod BattleBlock atualizado em " + selected + ". Abra o jogo com mod para conferir.");
    }
}
