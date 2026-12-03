using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using DawatiHub.Application;
using DawatiHub.Documents;
using DawatiHub.Infrastructure;

namespace DawatiHub.Desktop;

public partial class App : System.Windows.Application
{
    public static AppServices Services { get; private set; } = null!;
    public static AppSettings Settings { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnMainWindowClose;

        // Formatting is culture-stable: switching UI language never changes stored or printed values.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

        Settings = AppSettings.Load();
        ThemeService.Apply(Settings.Theme, this);

        if (string.IsNullOrWhiteSpace(Settings.Language))
        {
            var dialog = new LanguageDialog();
            if (dialog.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            Settings.Language = dialog.SelectedLanguage;
            Settings.Save();
        }

        LocalizationService.Apply(Settings.Language!, this);

        try
        {
            Services = await AppServices.CreateAsync(Settings);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                LocalizationService.Get("msg.startupFailed") + Environment.NewLine + ex.Message,
                LocalizationService.Get("app.title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var window = new MainWindow(Services);
        MainWindow = window;
        window.Show();
    }
}

public sealed class AppSettings
{
    public string? Language { get; set; }
    public string? DatabasePath { get; set; }
    public string? Theme { get; set; }

    public static string Folder
    {
        get
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DawatiHub");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public static string SettingsPath => Path.Combine(Folder, "settings.json");

    public static string DefaultDatabasePath => Path.Combine(Folder, "dawati.db");

    public static string DefaultBackupFolder => Path.Combine(Folder, "backups");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                settings.DatabasePath ??= DefaultDatabasePath;
                settings.Theme ??= "Light";
                return settings;
            }
        }
        catch
        {
            // A corrupt settings file must not stop the application.
        }

        return new AppSettings { DatabasePath = DefaultDatabasePath, Theme = "Light" };
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}

public sealed class AppServices
{
    private AppServices(
        SqliteDataStore store,
        CategoryService categories,
        FamilyService families,
        NameService names,
        SelectionService selection,
        SerialService serials,
        SearchService search,
        ReportService reports,
        DocumentExportService documents,
        BackupService backups,
        AppSettings settings)
    {
        Store = store;
        Categories = categories;
        Families = families;
        Names = names;
        Selection = selection;
        Serials = serials;
        Search = search;
        Reports = reports;
        Documents = documents;
        Backups = backups;
        Settings = settings;
    }

    public SqliteDataStore Store { get; }
    public CategoryService Categories { get; }
    public FamilyService Families { get; }
    public NameService Names { get; }
    public SelectionService Selection { get; }
    public SerialService Serials { get; }
    public SearchService Search { get; }
    public ReportService Reports { get; }
    public DocumentExportService Documents { get; }
    public BackupService Backups { get; }
    public AppSettings Settings { get; }

    public static async Task<AppServices> CreateAsync(AppSettings settings)
    {
        settings.DatabasePath ??= AppSettings.DefaultDatabasePath;
        var store = new SqliteDataStore(settings.DatabasePath);
        await store.InitializeAsync();

        var clock = new SystemClock();
        var reports = new ReportService(store, clock);
        var documents = new DocumentExportService(
            new HtmlDocumentRenderer(),
            new DocxDocumentRenderer(),
            new EdgePdfExporter());

        return new AppServices(
            store,
            new CategoryService(store, clock),
            new FamilyService(store, clock),
            new NameService(store, clock),
            new SelectionService(store, clock),
            new SerialService(store, clock),
            new SearchService(store),
            reports,
            documents,
            new BackupService(store.DatabasePath, AppSettings.DefaultBackupFolder),
            settings);
    }
}
