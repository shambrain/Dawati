using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using DawatiHub.Application;
using DawatiHub.Documents;
using DawatiHub.Domain;
using DawatiHub.Infrastructure;
using Microsoft.Win32;
using ValidationError = DawatiHub.Domain.ValidationError;

namespace DawatiHub.Desktop;

public partial class MainWindow : Window
{
    private readonly AppServices _services;

    private readonly ObservableCollection<Category> _categories = new();
    private readonly ObservableCollection<FamilyWithCounts> _families = new();
    private readonly ObservableCollection<FamilyWithCounts> _nameFamilyOptions = new();
    private readonly ObservableCollection<FamilyWithCounts> _selectionFamilyOptions = new();
    private readonly ObservableCollection<NameRecord> _names = new();
    private readonly ObservableCollection<NameSearchResult> _selected = new();
    private readonly ObservableCollection<SerialChange> _serialChanges = new();
    private readonly ObservableCollection<BackupInfo> _backups = new();
    private readonly ObservableCollection<AuditEntry> _audit = new();

    private Category? _editingCategory;
    private FamilyWithCounts? _editingFamily;
    private NameRecord? _editingName;
    private RenumberPlan? _plan;

    public MainWindow(AppServices services)
    {
        _services = services;
        InitializeComponent();

        CategoriesGrid.ItemsSource = _categories;
        FamiliesGrid.ItemsSource = _families;
        NamesGrid.ItemsSource = _names;
        SelectedGrid.ItemsSource = _selected;
        SerialChangesGrid.ItemsSource = _serialChanges;
        BackupsGrid.ItemsSource = _backups;
        AuditGrid.ItemsSource = _audit;

        FamilyCategoryFilter.ItemsSource = _categories;
        FamilyCategoryBox.ItemsSource = _categories;
        NameCategoryFilter.ItemsSource = _categories;
        SelectionCategory.ItemsSource = _categories;
        NumberingCategory.ItemsSource = _categories;
        DocumentCategory.ItemsSource = _categories;

        NameFamilyFilter.ItemsSource = _nameFamilyOptions;
        SelectionFamily.ItemsSource = _selectionFamilyOptions;

        DocumentPreset.ItemsSource = LabelPresets.All;
        DocumentPreset.SelectedIndex = 0;
        DocumentLabelDesign.ItemsSource = LabelDesigns.Live;
        DocumentLabelDesign.SelectedIndex = 0;
        DocumentType.SelectedIndex = 0;

        MainTabs.SelectedIndex = 0;
        SidebarDatabaseText.Text = Path.GetFileName(_services.Store.DatabasePath);
        SidebarDatabaseText.ToolTip = _services.Store.DatabasePath;
        ThemeLightRadio.IsChecked = ThemeService.Current != "Dark";
        ThemeDarkRadio.IsChecked = ThemeService.Current == "Dark";
        UpdatePageHeader();

        LocalizationService.LanguageChanged += ApplyLanguage;
        Closed += (_, _) => LocalizationService.LanguageChanged -= ApplyLanguage;
        Loaded += async (_, _) =>
        {
            ApplyLanguage();
            await RunAsync(RefreshAllAsync);
        };
    }

    private static string L(string key) => LocalizationService.Get(key);

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                L("msg.error") + Environment.NewLine + ex.Message,
                L("app.title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private bool ShowErrors(IReadOnlyList<ValidationError> errors)
    {
        if (errors.Count == 0)
        {
            return true;
        }

        var messages = errors.Select(e => L(e.Code)).Distinct();
        MessageBox.Show(
            this,
            string.Join(Environment.NewLine, messages),
            L("app.title"),
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return false;
    }

    private bool Confirm(string message)
        => MessageBox.Show(this, message, L("app.title"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private void SetStatus(string text) => StatusText.Text = text;

    // ------------------------------------------------------------ shell / navigation

    private static readonly string[] PageTitleKeys =
    {
        "page.home.title",
        "page.categories.title",
        "page.families.title",
        "page.names.title",
        "page.selection.title",
        "page.numbering.title",
        "page.documents.title",
        "page.backup.title",
        "page.settings.title"
    };

    private static readonly string[] PageDescriptionKeys =
    {
        "page.home.description",
        "page.categories.description",
        "page.families.description",
        "page.names.description",
        "page.selection.description",
        "page.numbering.description",
        "page.documents.description",
        "page.backup.description",
        "page.settings.description"
    };

    private bool _syncingNavigation;

    private readonly Dictionary<string, int> _lastPageByArea = new(StringComparer.Ordinal)
    {
        ["overview"] = 0,
        ["records"] = 1,
        ["preparation"] = 4,
        ["documents"] = 6,
        ["system"] = 7
    };

    private static string AreaForPage(int index) => index switch
    {
        0 => "overview",
        >= 1 and <= 3 => "records",
        >= 4 and <= 5 => "preparation",
        6 => "documents",
        _ => "system"
    };

    private void PrimaryNav_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingNavigation)
        {
            return;
        }

        if (sender is RadioButton { Tag: string area } && _lastPageByArea.TryGetValue(area, out var index))
        {
            MainTabs.SelectedIndex = index;
        }
    }

    private void SubNav_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingNavigation)
        {
            return;
        }

        if (sender is RadioButton { Tag: string tag } && int.TryParse(tag, out var index) &&
            index >= 0 && index < MainTabs.Items.Count)
        {
            MainTabs.SelectedIndex = index;
        }
    }

    private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        SyncNavigation();
        UpdatePageHeader();
    }

    private void UpdatePageHeader()
    {
        if (PageTitleText is null || PageDescriptionText is null || MainTabs is null)
        {
            return;
        }

        var index = MainTabs.SelectedIndex;
        if (index < 0 || index >= PageTitleKeys.Length)
        {
            index = 0;
        }

        PageTitleText.Text = L(PageTitleKeys[index]);
        PageDescriptionText.Text = L(PageDescriptionKeys[index]);
    }

    private void SyncNavigation()
    {
        if (MainTabs is null || SubNavBar is null)
        {
            return;
        }

        var index = MainTabs.SelectedIndex;
        if (index < 0)
        {
            index = 0;
        }

        var area = AreaForPage(index);
        _lastPageByArea[area] = index;

        _syncingNavigation = true;
        try
        {
            var primary = area switch
            {
                "overview" => NavOverview,
                "records" => NavRecords,
                "preparation" => NavPreparation,
                "documents" => NavDocuments,
                _ => NavSystem
            };

            if (primary.IsChecked != true)
            {
                primary.IsChecked = true;
            }

            ShowSubNavigation(area);

            var sub = index switch
            {
                1 => NavCategories,
                2 => NavFamilies,
                3 => NavNames,
                4 => NavSelection,
                5 => NavNumbering,
                7 => NavBackup,
                8 => NavSettings,
                _ => null
            };

            if (sub is not null && sub.IsChecked != true)
            {
                sub.IsChecked = true;
            }
        }
        finally
        {
            _syncingNavigation = false;
        }
    }

    private void ShowSubNavigation(string area)
    {
        var records = area == "records";
        var preparation = area == "preparation";
        var system = area == "system";

        SubNavBar.Visibility = records || preparation || system
            ? Visibility.Visible
            : Visibility.Collapsed;

        NavCategories.Visibility = records ? Visibility.Visible : Visibility.Collapsed;
        NavFamilies.Visibility = records ? Visibility.Visible : Visibility.Collapsed;
        NavNames.Visibility = records ? Visibility.Visible : Visibility.Collapsed;
        NavSelection.Visibility = preparation ? Visibility.Visible : Visibility.Collapsed;
        NavNumbering.Visibility = preparation ? Visibility.Visible : Visibility.Collapsed;
        NavBackup.Visibility = system ? Visibility.Visible : Visibility.Collapsed;
        NavSettings.Visibility = system ? Visibility.Visible : Visibility.Collapsed;
    }

    private void HomeShortcut_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && int.TryParse(tag, out var index))
        {
            MainTabs.SelectedIndex = index;
        }
    }

    // ------------------------------------------------------------------ theme

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        ApplyTheme(ThemeService.Current == "Dark" ? "Light" : "Dark");
    }

    private void ThemeLight_Checked(object sender, RoutedEventArgs e) => ApplyTheme("Light");

    private void ThemeDark_Checked(object sender, RoutedEventArgs e) => ApplyTheme("Dark");

    private void ApplyTheme(string theme)
    {
        if (!IsLoaded || App.Settings is null)
        {
            return;
        }

        if (!string.Equals(App.Settings.Theme, theme, StringComparison.OrdinalIgnoreCase))
        {
            App.Settings.Theme = theme;
            App.Settings.Save();
        }

        ThemeService.Apply(theme, System.Windows.Application.Current);
        ThemeLightRadio.IsChecked = ThemeService.Current != "Dark";
        ThemeDarkRadio.IsChecked = ThemeService.Current == "Dark";
        SetStatus(L("status.ready"));
    }

    private async Task RefreshAllAsync()
    {
        await LoadCategoriesAsync();
        await LoadFamiliesAsync();
        await LoadNameFamilyOptionsAsync();
        await LoadNamesAsync();
        await LoadSelectionFamilyOptionsAsync();
        await LoadSelectionAsync();
        await LoadHomeAsync();
        await LoadBackupsAsync();
        await LoadAuditAsync();
    }

    // ------------------------------------------------------------------ language

    private void ApplyLanguage()
    {
        RootGrid.FlowDirection = LocalizationService.FlowDirection;

        SidebarDatabaseText.Text = Path.GetFileName(_services.Store.DatabasePath);
        SidebarDatabaseText.ToolTip = _services.Store.DatabasePath;
        LanguageArabicButton.FontWeight = LocalizationService.IsArabic ? FontWeights.Bold : FontWeights.Normal;
        LanguageEnglishButton.FontWeight = LocalizationService.IsArabic ? FontWeights.Normal : FontWeights.Bold;
        ThemeLightRadio.IsChecked = ThemeService.Current != "Dark";
        ThemeDarkRadio.IsChecked = ThemeService.Current == "Dark";
        UpdatePageHeader();

        DocumentTypeMainList.Content = L("documents.mainList");
        DocumentTypeIndex.Content = L("documents.index");
        DocumentTypeLabels.Content = L("documents.labels");
        DocumentTypeEnvelope.Content = L("documents.envelope");
        DocumentTypeMissing.Content = L("documents.missing");

        var selectedReport = DocumentType.SelectedIndex;
        DocumentType.SelectedIndex = -1;
        DocumentType.SelectedIndex = selectedReport;

        CategoryCountText.Text = _categories.Count.ToString(CultureInfo.InvariantCulture);
        FamilyCountText.Text = _families.Count.ToString(CultureInfo.InvariantCulture);
        NameCountText.Text = _names.Count.ToString(CultureInfo.InvariantCulture);
        NameSelectedCountText.Text = $"{L("status.selected")}: {_names.Count(n => n.IsSelected)}";
        CategoryImpactText.Text = string.Empty;
        FamilyImpactText.Text = string.Empty;
        UpdateNameDiff();

        Title = L("app.title");

        ColAuditTime.Header = L("audit.time");
        ColAuditAction.Header = L("audit.action");
        ColAuditSummary.Header = L("audit.summary");
        ColAuditSummary.Visibility = LocalizationService.IsArabic ? Visibility.Collapsed : Visibility.Visible;
        ColAuditAction.Width = LocalizationService.IsArabic
            ? new DataGridLength(1, DataGridLengthUnitType.Star)
            : new DataGridLength(220);

        ColCategoryCode.Header = L("categories.code");
        ColCategoryName.Header = L("categories.name");
        ColCategoryArchived.Header = L("categories.archived");

        ColFamilySerial.Header = L("families.serial");
        ColFamilyCode.Header = L("families.code");
        ColFamilyCategory.Header = L("families.category");
        ColFamilyIntroducedBy.Header = L("families.introducedBy");
        ColFamilyRecommendedBy.Header = L("families.recommendedBy");
        ColFamilyDate.Header = L("families.date");
        ColFamilyNames.Header = L("families.names");
        ColFamilySelected.Header = L("families.selected");
        ColFamilyArchived.Header = L("categories.archived");

        ColNameFull.Header = L("names.fullName");
        ColNamePrefix.Header = L("names.prefix");
        ColNameSuffix.Header = L("names.suffix");
        ColNameSelected.Header = L("common.selected");
        ColNameArchived.Header = L("categories.archived");

        ColSelName.Header = L("names.fullName");
        ColSelFamily.Header = L("selection.family");
        ColSelCategory.Header = L("selection.category");
        ColSelSerial.Header = L("families.serial");

        ColChangeFamily.Header = L("numbering.family");
        ColChangeOld.Header = L("numbering.old");
        ColChangeNew.Header = L("numbering.new");
        ColChangeChanged.Header = L("numbering.changed");

        ColBackupName.Header = L("backup.list");
        ColBackupCreated.Header = L("backup.created");
        ColBackupSize.Header = L("backup.size");
        ColBackupHash.Header = L("backup.hash");
        ColBackupIntegrity.Header = L("backup.integrity");

        SettingsDatabasePathText.Text = _services.Store.DatabasePath;
        SettingsVersionText.Text = typeof(MainWindow).Assembly.GetName().Version?.ToString() ?? "1.0.0";
        BackupPathText.Text = _services.Backups.BackupDirectory;
        DocumentOutputText.Text = Path.Combine(AppSettings.Folder, "documents");
        UpdateDocumentPresetVisibility();
    }

    private async void Arabic_Click(object sender, RoutedEventArgs e) => await SwitchLanguageAsync("ar");

    private async void English_Click(object sender, RoutedEventArgs e) => await SwitchLanguageAsync("en");

    private async Task SwitchLanguageAsync(string language)
    {
        if (LocalizationService.Current == language)
        {
            return;
        }

        App.Settings.Language = language;
        App.Settings.Save();
        LocalizationService.Apply(language, System.Windows.Application.Current);
        await RunAsync(async () =>
        {
            await LoadHomeAsync();
            await LoadSelectionAsync();
            await LoadBackupsAsync();
            await LoadAuditAsync();
            SetStatus(L("status.ready"));
        });
    }

    // ------------------------------------------------------------------ home

    private async Task LoadHomeAsync()
    {
        var stats = await _services.Store.GetStatisticsAsync();
        StatCategories.Text = stats.Categories.ToString(CultureInfo.InvariantCulture);
        StatFamilies.Text = stats.Families.ToString(CultureInfo.InvariantCulture);
        StatNames.Text = stats.Names.ToString(CultureInfo.InvariantCulture);
        StatSelected.Text = stats.SelectedNames.ToString(CultureInfo.InvariantCulture);

        var integrity = await _services.Store.CheckIntegrityAsync();
        IntegrityText.Text = (integrity.Ok ? L("msg.integrityOk") : L("msg.integrityFail")) + "  —  " + integrity.Details;
        DatabasePathText.Text = _services.Store.DatabasePath;
        StatusSelectedText.Text = $"{L("status.selected")}: {stats.SelectedNames}";
        HeaderSelectedText.Text = $"{L("status.selected")}: {stats.SelectedNames}";
        HeaderSelectedBadge.Visibility = stats.SelectedNames > 0 ? Visibility.Visible : Visibility.Collapsed;
        HomeEmptyState.Visibility = stats.Categories + stats.Families + stats.Names == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private async Task LoadAuditAsync()
    {
        var entries = await _services.Store.GetAuditAsync(150);
        _audit.Clear();
        foreach (var entry in entries)
        {
            // The stored summary is canonical English. Arabic mode shows the localised action
            // label instead of leaking an English sentence into an Arabic screen.
            _audit.Add(new AuditEntry
            {
                Id = entry.Id,
                OccurredAt = entry.OccurredAt,
                Action = AuditLabel(entry.Action),
                EntityType = entry.EntityType,
                EntityId = entry.EntityId,
                Summary = LocalizationService.IsArabic ? string.Empty : entry.Summary,
                DetailJson = entry.DetailJson
            });
        }
    }

    private static string AuditLabel(string action)
    {
        var key = "audit." + action;
        var text = LocalizationService.Get(key);
        return text == key ? action : text;
    }

    // ------------------------------------------------------------------ categories

    private async Task LoadCategoriesAsync()
    {
        var selectedFilterId = (FamilyCategoryFilter.SelectedItem as Category)?.Id;
        var selectedFormId = (FamilyCategoryBox.SelectedItem as Category)?.Id;
        var selectedNameId = (NameCategoryFilter.SelectedItem as Category)?.Id;
        var selectedSelectionId = (SelectionCategory.SelectedItem as Category)?.Id;
        var selectedNumberingId = (NumberingCategory.SelectedItem as Category)?.Id;
        var selectedDocumentId = (DocumentCategory.SelectedItem as Category)?.Id;

        var list = await _services.Store.GetCategoriesAsync(includeArchived: true);
        _categories.Clear();
        foreach (var category in list)
        {
            _categories.Add(category);
        }

        CategoryCountText.Text = _categories.Count.ToString(CultureInfo.InvariantCulture);

        FamilyCategoryFilter.SelectedItem = _categories.FirstOrDefault(c => c.Id == selectedFilterId);
        FamilyCategoryBox.SelectedItem = _categories.FirstOrDefault(c => c.Id == selectedFormId);
        NameCategoryFilter.SelectedItem = _categories.FirstOrDefault(c => c.Id == selectedNameId);
        SelectionCategory.SelectedItem = _categories.FirstOrDefault(c => c.Id == selectedSelectionId);
        NumberingCategory.SelectedItem = _categories.FirstOrDefault(c => c.Id == selectedNumberingId);
        DocumentCategory.SelectedItem = _categories.FirstOrDefault(c => c.Id == selectedDocumentId);
    }

    private void ClearCategoryForm()
    {
        _editingCategory = null;
        CategoryCodeBox.Text = string.Empty;
        CategoryNameBox.Text = string.Empty;
        CategoryImpactText.Text = string.Empty;
        CategoriesGrid.SelectedItem = null;
    }

    private async void AddCategory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var result = await _services.Categories.CreateAsync(CategoryCodeBox.Text, CategoryNameBox.Text);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        ClearCategoryForm();
        await LoadCategoriesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.saved"));
    });

    private async void UpdateCategory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingCategory is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var result = await _services.Categories.UpdateAsync(_editingCategory.Id, CategoryCodeBox.Text, CategoryNameBox.Text);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadCategoriesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.saved"));
    });

    private async void ArchiveCategory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingCategory is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var impact = await _services.Categories.GetArchiveImpactAsync(_editingCategory.Id);
        var message = $"{L("msg.confirmArchive")}{Environment.NewLine}" +
                      $"{L("home.families")}: {impact.Families}   {L("home.names")}: {impact.Names}";
        if (!Confirm(message))
        {
            return;
        }

        var result = await _services.Categories.SetArchivedAsync(_editingCategory.Id, true);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadCategoriesAsync();
        await LoadFamiliesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.archived"));
    });

    private async void RestoreCategory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingCategory is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var result = await _services.Categories.SetArchivedAsync(_editingCategory.Id, false);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadCategoriesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.restored"));
    });

    private void NewCategory_Click(object sender, RoutedEventArgs e) => ClearCategoryForm();

    private async void RefreshCategories_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        await LoadCategoriesAsync();
        SetStatus(L("status.ready"));
    });

    private async void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _editingCategory = CategoriesGrid.SelectedItem as Category;
        if (_editingCategory is null)
        {
            return;
        }

        CategoryCodeBox.Text = _editingCategory.Code;
        CategoryNameBox.Text = _editingCategory.Name;

        await RunAsync(async () =>
        {
            var impact = await _services.Categories.GetArchiveImpactAsync(_editingCategory.Id);
            CategoryImpactText.Text =
                $"{L("categories.impact")}: {L("home.families")} = {impact.Families}, {L("home.names")} = {impact.Names}";
        });
    }

    // ------------------------------------------------------------------ families

    private async Task LoadFamiliesAsync()
    {
        var categoryId = (FamilyCategoryFilter.SelectedItem as Category)?.Id;
        var search = string.IsNullOrWhiteSpace(FamilySearchBox.Text)
            ? null
            : ArabicText.NormalizeForSearch(FamilySearchBox.Text);

        var list = await _services.Families.ListAsync(categoryId, includeArchived: true, search);
        _families.Clear();
        foreach (var family in list)
        {
            _families.Add(family);
        }

        FamilyCountText.Text = _families.Count.ToString(CultureInfo.InvariantCulture);
    }

    private async Task LoadNameFamilyOptionsAsync()
    {
        var selectedId = (NameFamilyFilter.SelectedItem as FamilyWithCounts)?.Family.Id;
        var categoryId = (NameCategoryFilter.SelectedItem as Category)?.Id;
        var list = await _services.Store.GetFamiliesAsync(categoryId, includeArchived: false);

        _nameFamilyOptions.Clear();
        foreach (var family in list)
        {
            _nameFamilyOptions.Add(family);
        }

        NameFamilyFilter.SelectedItem = _nameFamilyOptions.FirstOrDefault(f => f.Family.Id == selectedId);
    }

    private async Task LoadSelectionFamilyOptionsAsync()
    {
        var selectedId = (SelectionFamily.SelectedItem as FamilyWithCounts)?.Family.Id;
        var categoryId = (SelectionCategory.SelectedItem as Category)?.Id;
        var list = await _services.Store.GetFamiliesAsync(categoryId, includeArchived: false);

        _selectionFamilyOptions.Clear();
        foreach (var family in list)
        {
            _selectionFamilyOptions.Add(family);
        }

        SelectionFamily.SelectedItem = _selectionFamilyOptions.FirstOrDefault(f => f.Family.Id == selectedId);
    }

    private void ClearFamilyForm()
    {
        _editingFamily = null;
        FamilyCodeBox.Text = string.Empty;
        FamilySerialBox.Text = string.Empty;
        FamilyIntroducedByBox.Text = string.Empty;
        FamilyRecommendedByBox.Text = string.Empty;
        FamilyDateBox.Text = string.Empty;
        FamilyImpactText.Text = string.Empty;
        FamiliesGrid.SelectedItem = null;
    }

    private bool TryParseSerial(string text, out double serial)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out serial)
           || double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out serial);

    private bool TryParseDate(string text, out DateOnly? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        return false;
    }

    private async void AddFamily_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var category = FamilyCategoryBox.SelectedItem as Category;
        if (category is null)
        {
            SetStatus(L("validation.required"));
            return;
        }

        if (!TryParseSerial(FamilySerialBox.Text, out var serial))
        {
            ShowErrors(new[] { new ValidationError(ValidationCodes.SerialPositive, "serial") });
            return;
        }

        if (!TryParseDate(FamilyDateBox.Text, out var date))
        {
            SetStatus(L("msg.invalidDate"));
            return;
        }

        var result = await _services.Families.CreateAsync(
            category.Id,
            FamilyCodeBox.Text,
            serial,
            FamilyIntroducedByBox.Text,
            FamilyRecommendedByBox.Text,
            date);

        if (!ShowErrors(result.Errors))
        {
            return;
        }

        ClearFamilyForm();
        await LoadFamiliesAsync();
        await LoadNameFamilyOptionsAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.saved"));
    });

    private async void UpdateFamily_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingFamily is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        if (!TryParseSerial(FamilySerialBox.Text, out var serial))
        {
            ShowErrors(new[] { new ValidationError(ValidationCodes.SerialPositive, "serial") });
            return;
        }

        if (!TryParseDate(FamilyDateBox.Text, out var date))
        {
            SetStatus(L("msg.invalidDate"));
            return;
        }

        var result = await _services.Families.UpdateAsync(
            _editingFamily.Family.Id,
            FamilyCodeBox.Text,
            serial,
            FamilyIntroducedByBox.Text,
            FamilyRecommendedByBox.Text,
            date);

        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadFamiliesAsync();
        await LoadNameFamilyOptionsAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.saved"));
    });

    private async void ArchiveFamily_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingFamily is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var impact = await _services.Families.GetArchiveImpactAsync(_editingFamily.Family.Id);
        var message = $"{L("msg.confirmArchive")}{Environment.NewLine}" +
                      $"{L("home.names")}: {impact.Names}";
        if (!Confirm(message))
        {
            return;
        }

        var result = await _services.Families.SetArchivedAsync(_editingFamily.Family.Id, true);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadFamiliesAsync();
        await LoadNameFamilyOptionsAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.archived"));
    });

    private async void RestoreFamily_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingFamily is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var result = await _services.Families.SetArchivedAsync(_editingFamily.Family.Id, false);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadFamiliesAsync();
        await LoadNameFamilyOptionsAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.restored"));
    });

    private void NewFamily_Click(object sender, RoutedEventArgs e) => ClearFamilyForm();

    private async void FamilyCategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        await RunAsync(async () =>
        {
            await LoadFamiliesAsync();
            await LoadSelectionFamilyOptionsAsync();
        });
    }

    private async void SearchFamilies_Click(object sender, RoutedEventArgs e) => await RunAsync(LoadFamiliesAsync);

    private async void ClearFamilySearch_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        FamilySearchBox.Text = string.Empty;
        await LoadFamiliesAsync();
    });

    private async void FamiliesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _editingFamily = FamiliesGrid.SelectedItem as FamilyWithCounts;
        if (_editingFamily is null)
        {
            return;
        }

        FamilyCategoryBox.SelectedItem = _categories.FirstOrDefault(c => c.Id == _editingFamily.Category.Id);
        FamilyCodeBox.Text = _editingFamily.Family.Code;
        FamilySerialBox.Text = ArabicText.FormatSerial(_editingFamily.Family.Serial);
        FamilyIntroducedByBox.Text = _editingFamily.Family.IntroducedBy ?? string.Empty;
        FamilyRecommendedByBox.Text = _editingFamily.Family.RecommendedBy ?? string.Empty;
        FamilyDateBox.Text = _editingFamily.Family.IntroducedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

        await RunAsync(async () =>
        {
            var impact = await _services.Families.GetArchiveImpactAsync(_editingFamily.Family.Id);
            FamilyImpactText.Text = $"{L("home.names")}: {impact.Names}";
        });
    }

    // ------------------------------------------------------------------ names

    private async Task LoadNamesAsync()
    {
        var familyId = (NameFamilyFilter.SelectedItem as FamilyWithCounts)?.Family.Id;
        var search = string.IsNullOrWhiteSpace(NameSearchBox.Text)
            ? null
            : ArabicText.NormalizeForSearch(NameSearchBox.Text);
        var selectedOnly = NameSelectedOnly.IsChecked == true;

        var list = await _services.Names.ListAsync(familyId, includeArchived: true, selectedOnly: selectedOnly, search: search);
        _names.Clear();
        foreach (var name in list)
        {
            _names.Add(name);
        }

        NameCountText.Text = _names.Count.ToString(CultureInfo.InvariantCulture);
        NameSelectedCountText.Text = $"{L("status.selected")}: {_names.Count(n => n.IsSelected)}";
    }

    private void ClearNameForm()
    {
        _editingName = null;
        NamePrefixBox.Text = NameFormatting.DefaultHonorificPrefix;
        NameSuffixBox.Text = NameFormatting.DefaultHonorificSuffix;
        NamePart1Box.Text = string.Empty;
        NamePart2Box.Text = string.Empty;
        NamePart3Box.Text = string.Empty;
        NamePart4Box.Text = string.Empty;
        NamePart5Box.Text = string.Empty;
        NameFullNameBox.Text = string.Empty;
        NameDiffText.Text = string.Empty;
        NamesGrid.SelectedItem = null;
    }

    private string ComposeFromForm()
        => NameFormatting.ComposeFullName(
            NamePart1Box.Text,
            NamePart2Box.Text,
            NamePart3Box.Text,
            NamePart4Box.Text,
            NamePart5Box.Text);

    private void UpdateNameDiff()
    {
        var stored = NameFullNameBox.Text ?? string.Empty;
        var composed = ComposeFromForm();

        if (stored.Length == 0)
        {
            NameDiffText.Text = string.Empty;
            return;
        }

        NameDiffText.Text = string.Equals(stored, composed, StringComparison.Ordinal)
            ? $"{L("names.diff")}: {L("common.ok")}"
            : $"{L("names.stored")}: {stored}{Environment.NewLine}{L("names.composed")}: {composed}{Environment.NewLine}{L("msg.fullNameDiffers")}";
    }

    private void NamePart_Changed(object sender, TextChangedEventArgs e) => UpdateNameDiff();

    private void NameFullName_Changed(object sender, TextChangedEventArgs e) => UpdateNameDiff();

    private void RecomputeFullName_Click(object sender, RoutedEventArgs e)
    {
        NameFullNameBox.Text = ComposeFromForm();
        UpdateNameDiff();
    }

    private void ApplyNameForm(NameRecord name)
    {
        name.Part1 = NamePart1Box.Text;
        name.Part2 = NamePart2Box.Text;
        name.Part3 = NamePart3Box.Text;
        name.Part4 = NamePart4Box.Text;
        name.Part5 = NamePart5Box.Text;
        name.HonorificPrefix = NamePrefixBox.Text;
        name.HonorificSuffix = NameSuffixBox.Text;
        name.FullName = string.IsNullOrWhiteSpace(NameFullNameBox.Text)
            ? ComposeFromForm()
            : NameFullNameBox.Text;
    }

    private async void AddName_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var family = NameFamilyFilter.SelectedItem as FamilyWithCounts;
        if (family is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var name = new NameRecord { FamilyId = family.Family.Id };
        ApplyNameForm(name);

        var result = await _services.Names.CreateAsync(name);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        ClearNameForm();
        await LoadNamesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.saved"));
    });

    private async void UpdateName_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingName is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        ApplyNameForm(_editingName);
        var result = await _services.Names.UpdateAsync(_editingName);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadNamesAsync();
        SetStatus(L("msg.saved"));
    });

    private async void ArchiveName_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingName is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        if (!Confirm(L("msg.confirmArchive")))
        {
            return;
        }

        var result = await _services.Names.SetArchivedAsync(_editingName.Id, true);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadNamesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.archived"));
    });

    private async void RestoreName_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingName is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var result = await _services.Names.SetArchivedAsync(_editingName.Id, false);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadNamesAsync();
        await LoadHomeAsync();
        SetStatus(L("msg.restored"));
    });

    private async void SelectName_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingName is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        await _services.Store.SetNameSelectedAsync(_editingName.Id, true);
        await LoadNamesAsync();
        await LoadSelectionAsync();
    });

    private async void ClearNameSelection_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_editingName is null)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        await _services.Store.SetNameSelectedAsync(_editingName.Id, false);
        await LoadNamesAsync();
        await LoadSelectionAsync();
    });

    private void NewName_Click(object sender, RoutedEventArgs e) => ClearNameForm();

    private async void NameCategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        await RunAsync(async () =>
        {
            await LoadNameFamilyOptionsAsync();
            await LoadNamesAsync();
        });
    }

    private async void NameFamilyFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        await RunAsync(LoadNamesAsync);
    }

    private async void SearchNames_Click(object sender, RoutedEventArgs e) => await RunAsync(LoadNamesAsync);

    private async void ClearNameSearch_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        NameSearchBox.Text = string.Empty;
        await LoadNamesAsync();
    });

    private async void NameSelectedOnly_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        await RunAsync(LoadNamesAsync);
    }

    private void NamesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _editingName = NamesGrid.SelectedItem as NameRecord;
        if (_editingName is null)
        {
            return;
        }

        NamePrefixBox.Text = _editingName.HonorificPrefix;
        NameSuffixBox.Text = _editingName.HonorificSuffix;
        NamePart1Box.Text = _editingName.Part1 ?? string.Empty;
        NamePart2Box.Text = _editingName.Part2 ?? string.Empty;
        NamePart3Box.Text = _editingName.Part3 ?? string.Empty;
        NamePart4Box.Text = _editingName.Part4 ?? string.Empty;
        NamePart5Box.Text = _editingName.Part5 ?? string.Empty;
        NameFullNameBox.Text = _editingName.FullName;
        UpdateNameDiff();
    }

    // ------------------------------------------------------------------ selection

    private async Task LoadSelectionAsync()
    {
        var count = await _services.Selection.CountAsync();
        SelectionCountText.Text = $"{L("selection.count")}: {count}";
        StatusSelectedText.Text = $"{L("status.selected")}: {count}";
        StatSelected.Text = count.ToString(CultureInfo.InvariantCulture);

        var list = await _services.Selection.ListSelectedAsync(2000);
        _selected.Clear();
        foreach (var item in list)
        {
            _selected.Add(item);
        }
    }

    private async void SelectionCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        await RunAsync(LoadSelectionFamilyOptionsAsync);
    }

    private async void SelectWholeCategory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (SelectionCategory.SelectedItem is not Category category)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        await _services.Selection.SelectCategoryAsync(category.Id, true);
        await LoadSelectionAsync();
        SetStatus(L("msg.saved"));
    });

    private async void SelectWholeFamily_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (SelectionFamily.SelectedItem is not FamilyWithCounts family)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        await _services.Selection.SelectFamilyAsync(family.Family.Id, true);
        await LoadSelectionAsync();
        SetStatus(L("msg.saved"));
    });

    private async void SelectRange_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (SelectionCategory.SelectedItem is not Category category)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        if (!TryParseSerial(SelectionFromBox.Text, out var from) || !TryParseSerial(SelectionToBox.Text, out var to))
        {
            ShowErrors(new[] { new ValidationError(ValidationCodes.SerialPositive, "serial") });
            return;
        }

        var result = await _services.Selection.SelectRangeAsync(category.Id, from, to, true);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadSelectionAsync();
        SetStatus(L("msg.saved"));
    });

    private async void ClearRange_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (SelectionCategory.SelectedItem is not Category category)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        if (!TryParseSerial(SelectionFromBox.Text, out var from) || !TryParseSerial(SelectionToBox.Text, out var to))
        {
            ShowErrors(new[] { new ValidationError(ValidationCodes.SerialPositive, "serial") });
            return;
        }

        var result = await _services.Selection.SelectRangeAsync(category.Id, from, to, false);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadSelectionAsync();
        SetStatus(L("msg.saved"));
    });

    private async void ClearAllSelection_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (!Confirm(L("msg.confirmClearSelection")))
        {
            return;
        }

        await _services.Selection.ClearAsync();
        await LoadSelectionAsync();
        SetStatus(L("msg.saved"));
    });

    // ------------------------------------------------------------------ numbering

    private async void DiagnoseNumbering_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (NumberingCategory.SelectedItem is not Category category)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var diagnostics = await _services.Serials.DiagnoseAsync(category.Id);
        NumberingDiagnosticsText.Text =
            $"{L("home.families")}: {diagnostics.FamilyCount}    " +
            $"{L("numbering.old")}: {ArabicText.FormatSerial(diagnostics.MinSerial)}..{ArabicText.FormatSerial(diagnostics.MaxSerial)}{Environment.NewLine}" +
            $"{L("numbering.summary")}: " +
            $"{L("numbering.missing")} = {(diagnostics.MissingNumbers.Count == 0 ? L("common.none") : ReportService.FormatRanges(diagnostics.MissingNumbers))}    " +
            $"{L("numbering.duplicates")} = {(diagnostics.DuplicateSerials.Count == 0 ? L("common.none") : ReportService.FormatRanges(diagnostics.DuplicateSerials))}    " +
            $"{L("numbering.trailing")} = {diagnostics.TrailingGapCount}";

        if (diagnostics.IsClean)
        {
            NumberingDiagnosticsText.Text += Environment.NewLine + L("numbering.clean");
        }
    });

    private async void PreviewRenumber_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (NumberingCategory.SelectedItem is not Category category)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        _plan = await _services.Serials.PreviewAsync(category.Id);
        _serialChanges.Clear();
        foreach (var change in _plan.Changes)
        {
            _serialChanges.Add(change);
        }

        SetStatus($"{L("numbering.changed")}: {_plan.ChangedCount}");
    });

    private async void ApplyRenumber_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (_plan is null || NumberingCategory.SelectedItem is not Category category || _plan.CategoryId != category.Id)
        {
            SetStatus(L("numbering.preview"));
            return;
        }

        if (!Confirm($"{L("msg.confirmRenumber")}{Environment.NewLine}{L("numbering.changed")}: {_plan.ChangedCount}"))
        {
            return;
        }

        var result = await _services.Serials.ApplyAsync(_plan);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        _plan = null;
        _serialChanges.Clear();
        await LoadFamiliesAsync();
        await LoadHomeAsync();
        await LoadAuditAsync();
        SetStatus(L("msg.renumbered"));
    });

    private async void UndoRenumber_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var batch = await _services.Serials.GetUndoCandidateAsync();
        if (batch is null)
        {
            SetStatus(L("msg.nothingToUndo"));
            return;
        }

        if (!Confirm($"{L("common.undo")}: {batch.Changes.Count}?{Environment.NewLine}{L("numbering.warning")}"))
        {
            return;
        }

        var result = await _services.Serials.UndoAsync(batch.Id);
        if (!ShowErrors(result.Errors))
        {
            return;
        }

        await LoadFamiliesAsync();
        await LoadHomeAsync();
        await LoadAuditAsync();
        SetStatus(L("msg.undone"));
    });

    // ------------------------------------------------------------------ documents

    private void DocumentType_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateDocumentPresetVisibility();

    private void UpdateDocumentPresetVisibility()
    {
        if (DocumentPreset is null || DocumentPresetLabel is null)
        {
            return;
        }

        var visible = SelectedReportType() == ReportType.Labels;
        DocumentPreset.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        DocumentPresetLabel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        DocumentLabelDesign.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        DocumentLabelDesignLabel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

        var warningKey = SelectedReportType() switch
        {
            ReportType.Labels => "documents.warning.labels",
            ReportType.Envelope => "documents.warning.envelope",
            _ => null
        };

        if (DocumentWarningBadge is not null)
        {
            DocumentWarningBadge.Visibility = warningKey is null ? Visibility.Collapsed : Visibility.Visible;
        }

        if (DocumentWarningText is not null)
        {
            DocumentWarningText.Text = warningKey is null ? string.Empty : L(warningKey);
        }
    }

    private ReportType SelectedReportType()
    {
        if (DocumentType?.SelectedItem is ComboBoxItem item &&
            Enum.TryParse<ReportType>(item.Tag?.ToString(), out var type))
        {
            return type;
        }

        return ReportType.MainList;
    }

    private async Task<DocumentModel> BuildDocumentAsync()
    {
        var categoryId = (DocumentCategory.SelectedItem as Category)?.Id;
        var preset = (DocumentPreset.SelectedItem as LabelPreset)?.Key;
        var design = (DocumentLabelDesign.SelectedItem as LabelDesign)?.Key;
        return await _services.Reports.BuildAsync(new ReportRequest(SelectedReportType(), categoryId, preset, design));
    }

    private async void PreviewDocument_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var model = await BuildDocumentAsync();
        var folder = Path.Combine(AppSettings.Folder, "preview");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, DefaultDocumentName("pdf"));

        await _services.Documents.ExportPdfAsync(model, path);
        DocumentStatusText.Text = DocumentStatus(path, model);

        var preview = new PreviewWindow(path) { Owner = this };
        preview.Show();
    });

    private async void ExportPdf_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var dialog = new SaveFileDialog
        {
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = DefaultDocumentName("pdf"),
            InitialDirectory = EnsureOutputFolder()
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var model = await BuildDocumentAsync();
        await _services.Documents.ExportPdfAsync(model, dialog.FileName);
        DocumentStatusText.Text = DocumentStatus(dialog.FileName, model);
        SetStatus(L("msg.exportDone"));
    });

    private async void ExportDocx_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Word (*.docx)|*.docx",
            FileName = DefaultDocumentName("docx"),
            InitialDirectory = EnsureOutputFolder()
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var model = await BuildDocumentAsync();
        _services.Documents.ExportDocx(model, dialog.FileName);
        DocumentStatusText.Text = DocumentStatus(dialog.FileName, model);
        SetStatus(L("msg.exportDone"));
    });

    private string DocumentStatus(string path, DocumentModel model)
    {
        var warnings = model.Sections
            .SelectMany(s => s.Blocks)
            .OfType<FixedPagesBlock>()
            .Sum(b => b.WarningList.Count);
        var exported = $"{L("msg.exportedTo")}: {path}";
        return warnings == 0
            ? exported
            : $"{exported} — {L("documents.warning.overflow")} ({warnings})";
    }

    private static string EnsureOutputFolder()
    {
        var folder = Path.Combine(AppSettings.Folder, "documents");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private string DefaultDocumentName(string extension)
    {
        var type = SelectedReportType().ToString().ToLowerInvariant();
        return $"dawati-{type}-{DateTime.Now:yyyyMMdd-HHmmss}.{extension}";
    }

    // ------------------------------------------------------------------ backup

    private async Task LoadBackupsAsync()
    {
        var list = await _services.Backups.ListAsync();
        _backups.Clear();
        foreach (var backup in list)
        {
            _backups.Add(backup);
        }

        BackupCountText.Text = _backups.Count.ToString(CultureInfo.InvariantCulture);
        var latest = _backups.FirstOrDefault();
        var health = latest is null
            ? L("backup.none")
            : $"{L("backup.created")}: {latest.CreatedAt:yyyy-MM-dd HH:mm}  •  " +
              $"{L("backup.integrity")}: {(latest.IntegrityOk ? L("common.yes") : L("common.no"))}";

        BackupSummaryText.Text = latest is null
            ? L("backup.none")
            : latest.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        BackupHealthDetailText.Text = latest is null ? string.Empty : health;
        BackupHealthText.Text = health;
    }

    private async void CreateBackup_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var backup = await _services.Backups.CreateAsync(BackupLabelBox.Text);
        await LoadBackupsAsync();
        SetStatus(backup.IntegrityOk ? L("msg.backupCreated") : L("msg.integrityFail"));
    });

    private async void RestoreBackup_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (BackupsGrid.SelectedItem is not BackupInfo backup)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        if (!Confirm($"{L("backup.confirmRestore")}{Environment.NewLine}{backup.FileName}"))
        {
            return;
        }

        await _services.Backups.RestoreAsync(backup.Path);
        await _services.Store.InitializeAsync();
        await RefreshAllAsync();
        SetStatus(L("msg.restoreDone"));
    });

    private async void VerifyBackup_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        if (BackupsGrid.SelectedItem is not BackupInfo backup)
        {
            SetStatus(L("msg.selectRow"));
            return;
        }

        var integrity = await _services.Backups.VerifyAsync(backup.Path);
        MessageBox.Show(
            this,
            (integrity.Ok ? L("msg.integrityOk") : L("msg.integrityFail")) + Environment.NewLine + integrity.Details,
            L("app.title"),
            MessageBoxButton.OK,
            integrity.Ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    });
}
