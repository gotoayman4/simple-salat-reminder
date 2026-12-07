using AwqatSalaat.Data;
using AwqatSalaat.Helpers;
using AwqatSalaat.Services.Methods;
using AwqatSalaat.Services.Nominatim;
using AwqatSalaat.Services.QCH;
using SimpleSalatReminder.Helpers;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace SimpleSalatReminder.Views;

public sealed class PrayerRowVm
{
    public string Key { get; init; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Adjustment { get; set; }
    public bool UseGlobalPreAdhan { get; set; }
    public int PreAdhanMinutes { get; set; }
    public bool EnableIqamah { get; set; }
    public int IqamahMinutes { get; set; }
    public bool UseGlobalPreIqamah { get; set; }
    public int PreIqamahMinutes { get; set; }
}

public partial class SettingsWindow : Window
{
    private const string CustomSoundOption = "__custom__";

    /// <summary>Retired from the Adhan Voice dropdown (files no longer ship); stored selections are remapped on load.</summary>
    private static readonly AdhanSound[] RetiredAdhanSounds = [AdhanSound.Adhan1, AdhanSound.Adhan2, AdhanSound.AllahuAkbarDouble];

    private static readonly string[] PresetColorHexes =
    [
        "#FFD97706", "#FF059669", "#FFDC2626", // app defaults
        "#FFF59E0B", "#FF10B981", "#FF22C55E", "#FF0EA5E9",
        "#FF3B82F6", "#FF6366F1", "#FFA855F7", "#FFE11D48", "#FF64748B",
    ];

    private readonly AppController _controller;
    private readonly ObservableCollection<PrayerRowVm> _prayerRows = new();
    private readonly Dictionary<System.Windows.Controls.TextBlock, (string Key, string? Arg)> _soundStatusState = new();
    private bool _isInitializing = true;
    private bool _coordsResolvedForCity;
    private string _resolvedCity = string.Empty;
    private string _preAdhanColorHex = "#FFD97706";
    private string _iqamahColorHex = "#FF059669";
    private string _preIqamahColorHex = "#FFDC2626";

    private sealed record SoundOption(string Value, string Label);

    /// <summary>Raised when the user asks for an update check from the General tab.</summary>
    public event Action? UpdateCheckRequested;

    public SettingsWindow(AppController controller)
    {
        _controller = controller;
        InitializeComponent();
        PopulateControls();
        _isInitializing = false;
        ApplyLocalization(_controller.Settings.DisplayLanguage);
        PreAdhanSoundCheck.Checked += (_, _) => UpdateSoundRowEnabled();
        PreAdhanSoundCheck.Unchecked += (_, _) => UpdateSoundRowEnabled();
        IqamahSoundCheck.Checked += (_, _) => UpdateSoundRowEnabled();
        IqamahSoundCheck.Unchecked += (_, _) => UpdateSoundRowEnabled();
        UpdateSoundRowEnabled();
        Closed += (_, _) => _controller.Audio.Stop();
    }

    private void PopulateControls()
    {
        var s = _controller.Settings;

        // Tab 1
        LanguageBox.SelectedValue = s.DisplayLanguage;
        TimePatternBox.SelectedValue = s.ShortTimePattern;
        BindEnumCombo(CalendarBox, s.CalendarType, s.DisplayLanguage);
        HijriAdjBox.Text = s.HijriAdjustment.ToString();
        StartupCheck.IsChecked = s.LaunchOnWindowsStartup;

        CountryBox.ItemsSource = CountriesProvider.GetCountries();
        CountryBox.SelectedValue = s.CountryCode;
        PopulateCityOptions(s.CountryCode, s.City);
        CityBox.Text = s.City;
        LatBox.Text = s.Latitude.ToString(CultureInfo.InvariantCulture);
        LonBox.Text = s.Longitude.ToString(CultureInfo.InvariantCulture);
        _resolvedCity = s.City;
        _coordsResolvedForCity = true;
        UpdateLocationSummary();

        BindEnumCombo(ServiceBox, s.Service, s.DisplayLanguage, x => x != PrayerTimesService.CSV);

        QchCityBox.ItemsSource = QchCities.Cities;
        QchCityBox.SelectedValue = s.QchCity;
        UpdateQchCityVisibility();

        BindMethodCombo(LocationLookupService.NormalizeMethodId(s.CalculationMethodId), s.DisplayLanguage);

        BindEnumCombo(SchoolBox, s.School, s.DisplayLanguage);
        BindEnumCombo(HighLatBox, s.HighLatitudeMethod, s.DisplayLanguage);

        // Tab 2
        GlobalPreAdhanBox.Text = s.GlobalPreAdhanMinutes.ToString();
        PreAdhanSoundCheck.IsChecked = s.EnablePreAdhanSound;
        BindSoundCombo(PreAdhanSoundBox, s.PreAdhanSoundFile);
        PreAdhanSoundFileBox.Text = s.PreAdhanSoundFile;
        RepeatPreAdhanCheck.IsChecked = s.RepeatPreAdhanSound;
        PreAdhanToastCheck.IsChecked = s.EnablePreAdhanToast;

        BindEnumCombo(AdhanSoundBox, s.AdhanSound, s.DisplayLanguage, x => !RetiredAdhanSounds.Contains(x));
        CustomAdhanBox.Text = s.CustomAdhanFile;
        CustomFajrAdhanBox.Text = s.CustomFajrAdhanFile;
        AdhanToastCheck.IsChecked = s.EnableAdhanToast;

        EnableIqamahCheck.IsChecked = s.EnableIqamah;
        GlobalPreIqamahBox.Text = s.GlobalPreIqamahMinutes.ToString();
        PreIqamahSoundCheck.IsChecked = s.EnablePreIqamahSound;
        IqamahSoundCheck.IsChecked = s.EnableIqamahSound;
        BindSoundCombo(IqamahSoundBox, s.IqamahSoundFile);
        IqamahSoundFileBox.Text = s.IqamahSoundFile;
        IqamahToastCheck.IsChecked = s.EnableIqamahToast;

        _prayerRows.Clear();
        foreach (var key in AppSettings.OrderedPrayerKeys)
        {
            var cfg = s.GetPrayer(key);
            _prayerRows.Add(new PrayerRowVm
            {
                Key = key,
                DisplayName = LocaleManager.Default.Get($"Data.Salaat.{key}"),
                Adjustment = cfg.TimeAdjustmentMinutes,
                UseGlobalPreAdhan = cfg.UseGlobalPreAdhan,
                PreAdhanMinutes = cfg.PreAdhanMinutes,
                EnableIqamah = cfg.EnableIqamah,
                IqamahMinutes = cfg.IqamahMinutesAfterAdhan,
                UseGlobalPreIqamah = cfg.UseGlobalPreIqamah,
                PreIqamahMinutes = cfg.PreIqamahMinutes
            });
        }
        PrayersConfigGrid.ItemsSource = _prayerRows;

        // Tab 3
        BindEnumCombo(ViewModeBox, s.Appearance.ViewMode, s.DisplayLanguage);
        BindEnumCombo(PillLayoutBox, s.Appearance.PillLayout, s.DisplayLanguage);
        BindEnumCombo(AnchorBox, s.Appearance.Anchor, s.DisplayLanguage);

        AutoHideFullscreenCheck.IsChecked = s.Appearance.AutoHideInFullscreen;
        ShowNameCheck.IsChecked = s.Appearance.ShowPrayerName;
        ShowTimeCheck.IsChecked = s.Appearance.ShowPrayerTime;
        ShowCountdownCheck.IsChecked = s.Appearance.ShowCountdown;
        ShowSecondsCheck.IsChecked = s.Appearance.ShowSeconds;
        ShowIqamahBadgeCheck.IsChecked = s.Appearance.ShowIqamahBadge;

        BindEnumCombo(ThemeBox, s.Appearance.Theme, s.DisplayLanguage);

        FontSizeSlider.Value = s.Appearance.FontSize;
        OpacitySlider.Value = s.Appearance.Opacity;
        RadiusSlider.Value = s.Appearance.CornerRadius;

        _preAdhanColorHex = s.Appearance.PreAdhanColorHex;
        _iqamahColorHex = s.Appearance.IqamahColorHex;
        _preIqamahColorHex = s.Appearance.PreIqamahColorHex;
        RefreshSwatches();

        UpdateCustomFilePanels();
        UpdateSoundRowEnabled();
    }

    private static string GetAppVersion() => AppHelpers.GetAppVersion();

    private void ApplyLocalization(string? lang)
    {
        var code = string.IsNullOrWhiteSpace(lang) ? "en" : lang;
        LocaleManager.Default.Current = code;

        FlowDirection = LocalizationService.IsRtl(code)
            ? System.Windows.FlowDirection.RightToLeft
            : System.Windows.FlowDirection.LeftToRight;

        Title = LocalizationService.Get("App.SettingsTitle", code);
        SaveBtn.Content = LocalizationService.Get("Common.Save", code);
        CancelBtn.Content = LocalizationService.Get("Common.Cancel", code);

        TabGeneral.Header = LocalizationService.Get("Tab.General", code);
        TabLocation.Header = LocalizationService.Get("Tab.Location", code);
        TabReminders.Header = LocalizationService.Get("Tab.Reminders", code);
        TabAppearance.Header = LocalizationService.Get("Tab.Appearance", code);

        // Tab 1
        GenHeaderText.Text = LocalizationService.Get("Gen.Header", code);
        LanguageLabel.Text = LocalizationService.Get("Gen.Language", code);
        TimeFormatLabel.Text = LocalizationService.Get("Gen.TimeFormat", code);
        TimeAutoItem.Content = LocalizationService.Get("Gen.TimeAuto", code);
        Time24Item.Content = LocalizationService.Get("Gen.Time24", code);
        Time12Item.Content = LocalizationService.Get("Gen.Time12", code);
        Time12ShortItem.Content = LocalizationService.Get("Gen.Time12Short", code);
        CalendarLabel.Text = LocalizationService.Get("Gen.Calendar", code);

        RebindEnumCombo<CalendarType>(CalendarBox, code);
        RebindEnumCombo<PrayerTimesService>(ServiceBox, code, x => x != PrayerTimesService.CSV);
        RebindMethodCombo(code);
        RebindEnumCombo<School>(SchoolBox, code);
        RebindEnumCombo<HighLatitudeMethod>(HighLatBox, code);
        RebindEnumCombo<AdhanSound>(AdhanSoundBox, code, x => !RetiredAdhanSounds.Contains(x));
        RebindEnumCombo<FixedViewMode>(ViewModeBox, code);
        RebindEnumCombo<PillLayoutMode>(PillLayoutBox, code);
        RebindEnumCombo<PillAnchor>(AnchorBox, code);
        RebindEnumCombo<AppThemeMode>(ThemeBox, code);
        AdjustDaysLabel.Text = LocalizationService.Get("Gen.AdjustDays", code);
        StartupCheck.Content = LocalizationService.Get("Gen.Startup", code);
        VersionLabel.Text = LocalizationService.Get("Gen.Version", code);
        VersionValueText.Text = GetAppVersion();
        CheckUpdatesBtn.Content = LocalizationService.Get("Tray.CheckUpdates", code);

        LocHeaderText.Text = LocalizationService.Get("Loc.Header", code);
        AutoDetectBtn.Content = LocalizationService.Get("Loc.AutoDetect", code);
        CountryLabel.Text = LocalizationService.Get("Loc.Country", code);
        CityLabel.Text = LocalizationService.Get("Loc.City", code);
        SearchCityBtn.Content = LocalizationService.Get("Loc.SearchBtn", code);
        CityBox.ToolTip = LocalizationService.Get("Loc.SearchHint", code);
        AdvancedCoordsExpander.Header = LocalizationService.Get("Loc.AdvancedCoords", code);
        LatLabel.Text = LocalizationService.Get("Loc.Latitude", code);
        LonLabel.Text = LocalizationService.Get("Loc.Longitude", code);

        SvcHeaderText.Text = LocalizationService.Get("Svc.Header", code);
        ProviderLabel.Text = LocalizationService.Get("Svc.Provider", code);
        QchCityLabel.Text = LocalizationService.Get("Svc.QchCity", code);
        MethodLabel.Text = LocalizationService.Get("Svc.Method", code);
        SchoolLabel.Text = LocalizationService.Get("Svc.School", code);
        HighLatLabel.Text = LocalizationService.Get("Svc.HighLat", code);

        // Tab 2
        PreAdhanHeaderText.Text = LocalizationService.Get("Rem.PreAdhanHeader", code);
        DefaultPreAdhanLabel.Text = LocalizationService.Get("Rem.DefaultMin", code);
        ReminderSoundLabel.Text = LocalizationService.Get("Rem.Sound", code);
        PreAdhanSoundCheck.Content = LocalizationService.Get("Rem.PlaySound", code);
        TestPreAdhanBtn.Content = LocalizationService.Get("Common.Test", code);
        StopPreAdhanBtn.Content = LocalizationService.Get("Common.Stop", code);
        RepeatPreAdhanCheck.Content = LocalizationService.Get("Rem.LoopSound", code);
        PreAdhanToastCheck.Content = LocalizationService.Get("Rem.ShowToast", code);
        RebindSoundCombo(PreAdhanSoundBox, PreAdhanSoundFileBox);

        AdhanHeaderText.Text = LocalizationService.Get("Rem.AdhanHeader", code);
        AdhanVoiceLabel.Text = LocalizationService.Get("Rem.AdhanVoice", code);
        TestAdhanVoiceBtn.Content = LocalizationService.Get("Common.Test", code);
        StopAdhanVoiceBtn.Content = LocalizationService.Get("Common.Stop", code);
        CustomStdLabel.Text = LocalizationService.Get("Rem.CustomStd", code);
        CustomFajrLabel.Text = LocalizationService.Get("Rem.CustomFajr", code);
        BrowseStdBtn.Content = LocalizationService.Get("Common.Browse", code);
        BrowseFajrBtn.Content = LocalizationService.Get("Common.Browse", code);
        TestCustomStdBtn.Content = LocalizationService.Get("Common.Test", code);
        TestCustomFajrBtn.Content = LocalizationService.Get("Common.Test", code);
        StopCustomStdBtn.Content = LocalizationService.Get("Common.Stop", code);
        StopCustomFajrBtn.Content = LocalizationService.Get("Common.Stop", code);
        AdhanToastCheck.Content = LocalizationService.Get("Rem.AdhanToast", code);

        IqamahHeaderText.Text = LocalizationService.Get("Rem.IqamahHeader", code);
        EnableIqamahCheck.Content = LocalizationService.Get("Rem.EnableIqamah", code);
        PreIqamahLabel.Text = LocalizationService.Get("Rem.PreIqamahMin", code);
        PreIqamahSoundCheck.Content = LocalizationService.Get("Rem.PreIqamahSound", code);
        IqamahSoundLabel.Text = LocalizationService.Get("Rem.IqamahSoundFile", code);
        IqamahSoundCheck.Content = LocalizationService.Get("Rem.PlayAtIqamah", code);
        TestIqamahBtn.Content = LocalizationService.Get("Common.Test", code);
        StopIqamahBtn.Content = LocalizationService.Get("Common.Stop", code);
        IqamahToastCheck.Content = LocalizationService.Get("Rem.IqamahToast", code);
        PerPrayerHeaderText.Text = LocalizationService.Get("Rem.PerPrayerHeader", code);
        RebindSoundCombo(IqamahSoundBox, IqamahSoundFileBox);

        foreach (var (statusBox, (key, arg)) in _soundStatusState)
        {
            SetSoundStatus(statusBox, key, arg);
        }

        ColPrayer.Header = LocalizationService.Get("Col.Prayer", code);
        ColAdjust.Header = LocalizationService.Get("Col.Adjust", code);
        ColGlobalPre.Header = LocalizationService.Get("Col.GlobalPre", code);
        ColPreAdhan.Header = LocalizationService.Get("Col.PreAdhan", code);
        ColIqamahOn.Header = LocalizationService.Get("Col.IqamahOn", code);
        ColIqamah.Header = LocalizationService.Get("Col.Iqamah", code);
        ColGlobalPreIq.Header = LocalizationService.Get("Col.GlobalPreIq", code);
        ColPreIq.Header = LocalizationService.Get("Col.PreIq", code);

        foreach (var row in _prayerRows)
        {
            row.DisplayName = LocaleManager.Default.Get($"Data.Salaat.{row.Key}");
        }
        PrayersConfigGrid.Items.Refresh();

        // Tab 3
        ModeHeaderText.Text = LocalizationService.Get("App.ModeHeader", code);
        DisplayModeLabel.Text = LocalizationService.Get("App.DisplayMode", code);
        PillLayoutLabel.Text = LocalizationService.Get("App.PillLayout", code);
        AnchorLabel.Text = LocalizationService.Get("App.Anchor", code);
        ResetAnchorBtn.Content = LocalizationService.Get("App.ResetAnchor", code);
        AutoHideFullscreenCheck.Content = LocalizationService.Get("App.AutoHide", code);
        VisibleHeaderText.Text = LocalizationService.Get("App.VisibleHeader", code);
        ShowNameCheck.Content = LocalizationService.Get("App.ShowName", code);
        ShowTimeCheck.Content = LocalizationService.Get("App.ShowTime", code);
        ShowCountdownCheck.Content = LocalizationService.Get("App.ShowCountdown", code);
        ShowSecondsCheck.Content = LocalizationService.Get("App.ShowSeconds", code);
        ShowIqamahBadgeCheck.Content = LocalizationService.Get("App.ShowIqamahBadge", code);
        StyleHeaderText.Text = LocalizationService.Get("App.StyleHeader", code);
        ThemeLabel.Text = LocalizationService.Get("App.Theme", code);
        FontSizeLabel.Text = LocalizationService.Get("App.FontSize", code);
        OpacityLabel.Text = LocalizationService.Get("App.Opacity", code);
        RadiusLabel.Text = LocalizationService.Get("App.Radius", code);
        PreAdhanColorLabel.Text = LocalizationService.Get("App.PreAdhanColor", code);
        IqamahColorLabel.Text = LocalizationService.Get("App.IqamahColor", code);
        PreIqamahColorLabel.Text = LocalizationService.Get("App.PreIqamahColor", code);
        ResetColorsBtn.Content = LocalizationService.Get("App.ResetColors", code);
        PreAdhanColorSwatch.ToolTip = LocalizationService.Get("App.SwatchTooltip", code);
        IqamahColorSwatch.ToolTip = LocalizationService.Get("App.SwatchTooltip", code);
        PreIqamahColorSwatch.ToolTip = LocalizationService.Get("App.SwatchTooltip", code);
    }

    private static void BindEnumCombo<T>(System.Windows.Controls.ComboBox box, T selected, string? lang, Func<T, bool>? filter = null)
        where T : struct, Enum
    {
        var items = Enum.GetValues<T>()
            .Where(v => filter is null || filter(v))
            .Select(v => new { Value = v, Label = LocalizationService.Get($"Enum.{typeof(T).Name}.{v}", lang) })
            .ToList();

        box.DisplayMemberPath = "Label";
        box.SelectedValuePath = "Value";
        box.ItemsSource = items;
        box.SelectedValue = selected;
    }

    private static void RebindEnumCombo<T>(System.Windows.Controls.ComboBox box, string? lang, Func<T, bool>? filter = null)
        where T : struct, Enum
    {
        var current = box.SelectedValue is T val ? val : default;
        BindEnumCombo(box, current, lang, filter);
    }

    private void BindMethodCombo(string selectedId, string? lang)
    {
        var items = CalculationMethod.AvailableMethods
            .Select(m => new { Value = m.Id, Label = LocalizationService.Get($"Method.{m.Id}", lang) })
            .OrderBy(x => x.Label, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        MethodBox.DisplayMemberPath = "Label";
        MethodBox.SelectedValuePath = "Value";
        MethodBox.ItemsSource = items;
        MethodBox.SelectedValue = LocationLookupService.NormalizeMethodId(selectedId);
    }

    private void RebindMethodCombo(string? lang)
    {
        var current = MethodBox.SelectedValue?.ToString() ?? "MAKKAH";
        BindMethodCombo(current, lang);
    }

    private void LanguageBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        ApplyLocalization(LanguageBox.SelectedValue?.ToString());
    }

    private void CountryBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        var cc = CountryBox.SelectedValue?.ToString();
        if (!string.IsNullOrWhiteSpace(cc))
        {
            MethodBox.SelectedValue = LocationLookupService.SuggestMethodForCountry(cc);
            PopulateCityOptions(cc, CityBox.Text.Trim());
            if (!string.Equals(cc, "QA", StringComparison.OrdinalIgnoreCase)
                && ServiceBox.SelectedValue is PrayerTimesService.QCH)
            {
                ServiceBox.SelectedValue = PrayerTimesService.Local;
            }
            _coordsResolvedForCity = false;
        }
    }

    private void ServiceBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        UpdateQchCityVisibility();
    }

    private void CityBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (CityBox.SelectedItem is string picked && !string.IsNullOrWhiteSpace(picked))
        {
            if (!string.Equals(picked, _resolvedCity, StringComparison.OrdinalIgnoreCase))
            {
                _coordsResolvedForCity = false;
            }
            UpdateLocationSummary();
        }
    }

    private void PopulateCityOptions(string? countryCode, string? currentCity = null, IReadOnlyList<string>? detectedOptions = null)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<string>();

        if (!string.IsNullOrWhiteSpace(currentCity) && seen.Add(currentCity.Trim()))
        {
            items.Add(currentCity.Trim());
        }

        if (detectedOptions is not null)
        {
            foreach (var opt in detectedOptions)
            {
                if (!string.IsNullOrWhiteSpace(opt) && seen.Add(opt.Trim()))
                {
                    items.Add(opt.Trim());
                }
            }
        }

        foreach (var opt in LocationLookupService.GetSuggestedCitiesForCountry(countryCode))
        {
            if (!string.IsNullOrWhiteSpace(opt) && seen.Add(opt.Trim()))
            {
                items.Add(opt.Trim());
            }
        }

        var prevText = CityBox.Text;
        CityBox.ItemsSource = items;
        if (!string.IsNullOrWhiteSpace(currentCity))
        {
            CityBox.Text = currentCity;
        }
        else if (!string.IsNullOrWhiteSpace(prevText))
        {
            CityBox.Text = prevText;
        }
    }

    private void UpdateQchCityVisibility()
    {
        var isQch = ServiceBox.SelectedValue is PrayerTimesService.QCH;
        var vis = isQch ? Visibility.Visible : Visibility.Collapsed;
        QchCityLabel.Visibility = vis;
        QchCityBox.Visibility = vis;
    }

    private async void AutoDetect_Click(object sender, RoutedEventArgs e)
    {
        var lang = LanguageBox.SelectedValue?.ToString();
        AutoDetectBtn.IsEnabled = false;
        SearchStatusText.Text = LocalizationService.Get("Loc.Detecting", lang);

        try
        {
            var detected = await LocationLookupService.AutoDetectAsync();
            if (detected is not null)
            {
                _isInitializing = true;
                try
                {
                    if (!string.IsNullOrWhiteSpace(detected.CountryCode))
                    {
                        CountryBox.SelectedValue = detected.CountryCode;
                        MethodBox.SelectedValue = LocationLookupService.SuggestMethodForCountry(detected.CountryCode);
                        if (!string.Equals(detected.CountryCode, "QA", StringComparison.OrdinalIgnoreCase)
                            && ServiceBox.SelectedValue is PrayerTimesService.QCH)
                        {
                            ServiceBox.SelectedValue = PrayerTimesService.Local;
                            UpdateQchCityVisibility();
                        }
                    }

                    PopulateCityOptions(detected.CountryCode, detected.City, detected.CityOptions);
                    CityBox.Text = detected.City;
                    LatBox.Text = detected.Latitude.ToString(CultureInfo.InvariantCulture);
                    LonBox.Text = detected.Longitude.ToString(CultureInfo.InvariantCulture);
                    _resolvedCity = detected.City;
                    _coordsResolvedForCity = true;
                    SearchStatusText.Text = detected.DisplayName;
                    UpdateLocationSummary();
                }
                finally
                {
                    _isInitializing = false;
                }
            }
            else
            {
                SearchStatusText.Text = "Could not detect location automatically. Please search your city.";
            }
        }
        finally
        {
            AutoDetectBtn.IsEnabled = true;
        }
    }

    private async void CityBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await SearchCityAsync();
        }
    }

    private async void SearchCity_Click(object sender, RoutedEventArgs e)
    {
        await SearchCityAsync();
    }

    private async Task SearchCityAsync()
    {
        var query = CityBox.Text.Trim();
        if (string.IsNullOrEmpty(query)) return;

        var lang = LanguageBox.SelectedValue?.ToString();
        var cc = CountryBox.SelectedValue?.ToString();

        try
        {
            SearchStatusText.Text = LocalizationService.Get("Loc.Searching", lang);
            var places = await LocationLookupService.SearchCitiesAsync(query, cc);
            if (places.Length == 0 && !string.IsNullOrWhiteSpace(cc))
            {
                places = await LocationLookupService.SearchCitiesAsync(query, null);
            }

            SearchResultsList.ItemsSource = places;
            SearchResultsList.Visibility = places.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchStatusText.Text = places.Length > 0 ? $"{places.Length} found — click one to select" : "No results found";
        }
        catch (Exception ex)
        {
            SearchStatusText.Text = ex.Message;
        }
    }

    private void SearchResults_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SearchResultsList.SelectedItem is Place place)
        {
            ApplyPlace(place);
            SearchResultsList.Visibility = Visibility.Collapsed;
            SearchStatusText.Text = place.DisplayName;
        }
    }

    private void ApplyPlace(Place place)
    {
        _isInitializing = true;
        try
        {
            LatBox.Text = place.Latitude.ToString(CultureInfo.InvariantCulture);
            LonBox.Text = place.Longitude.ToString(CultureInfo.InvariantCulture);

            var cc = place.Address?.CountryCode?.ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(cc))
            {
                CountryBox.SelectedValue = cc;
                MethodBox.SelectedValue = LocationLookupService.SuggestMethodForCountry(cc);
                if (!string.Equals(cc, "QA", StringComparison.OrdinalIgnoreCase)
                    && ServiceBox.SelectedValue is PrayerTimesService.QCH)
                {
                    ServiceBox.SelectedValue = PrayerTimesService.Local;
                    UpdateQchCityVisibility();
                }
            }

            var city = LocationLookupService.ExtractCityName(place);
            var options = LocationLookupService.ExtractCityOptions(place, cc);
            PopulateCityOptions(cc ?? CountryBox.SelectedValue?.ToString(), city, options);
            CityBox.Text = city;

            _resolvedCity = city;
            _coordsResolvedForCity = true;
            UpdateLocationSummary();
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private void UpdateLocationSummary()
    {
        var city = CityBox.Text.Trim();
        var cc = CountryBox.SelectedValue?.ToString() ?? "";
        LocationSummaryText.Text = string.IsNullOrWhiteSpace(city)
            ? cc
            : $"{city}, {cc} ({LatBox.Text}, {LonBox.Text})";
    }

    private string? PickMp3File()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Audio files (*.mp3;*.wav;*.wma)|*.mp3;*.wav;*.wma|All files (*.*)|*.*"
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    private void BrowsePreAdhanSound_Click(object sender, RoutedEventArgs e)
    {
        if (PickMp3File() is { } f) PreAdhanSoundFileBox.Text = f;
    }

    private void BrowseCustomAdhan_Click(object sender, RoutedEventArgs e)
    {
        if (PickMp3File() is { } f) CustomAdhanBox.Text = f;
    }

    private void BrowseCustomFajrAdhan_Click(object sender, RoutedEventArgs e)
    {
        if (PickMp3File() is { } f) CustomFajrAdhanBox.Text = f;
    }

    private void BrowseIqamahSound_Click(object sender, RoutedEventArgs e)
    {
        if (PickMp3File() is { } f) IqamahSoundFileBox.Text = f;
    }

    // --- Sound pickers, test & stop ---

    private void BindSoundCombo(System.Windows.Controls.ComboBox box, string? storedPath)
    {
        var lang = LanguageBox.SelectedValue?.ToString();
        var items = NotificationSounds.BuiltIn
            .Select(entry => new SoundOption(entry.RelativePath, NotificationSounds.DisplayName(entry, lang)))
            .Append(new SoundOption(CustomSoundOption, LocalizationService.Get("Sound.CustomFile", lang)))
            .ToList();

        box.DisplayMemberPath = nameof(SoundOption.Label);
        box.SelectedValuePath = nameof(SoundOption.Value);
        box.ItemsSource = items;

        var match = NotificationSounds.FindByPath(storedPath);
        box.SelectedValue = match?.RelativePath ?? CustomSoundOption;
    }

    private void RebindSoundCombo(System.Windows.Controls.ComboBox box, System.Windows.Controls.TextBox fileBox)
    {
        var current = box.SelectedValue?.ToString();
        BindSoundCombo(box, current == CustomSoundOption ? fileBox.Text : current);
        UpdateCustomFilePanels();
    }

    private void SoundPicker_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        UpdateCustomFilePanels();
        _controller.Audio.Stop();
    }

    private void UpdateCustomFilePanels()
    {
        PreAdhanCustomFilePanel.Visibility = IsCustomSound(PreAdhanSoundBox) ? Visibility.Visible : Visibility.Collapsed;
        IqamahCustomFilePanel.Visibility = IsCustomSound(IqamahSoundBox) ? Visibility.Visible : Visibility.Collapsed;
    }

    private static bool IsCustomSound(System.Windows.Controls.ComboBox box)
        => box.SelectedValue?.ToString() == CustomSoundOption;

    private static string ResolveSoundPath(System.Windows.Controls.ComboBox box, System.Windows.Controls.TextBox fileBox)
        => IsCustomSound(box) ? fileBox.Text.Trim() : box.SelectedValue?.ToString() ?? string.Empty;

    private void UpdateSoundRowEnabled()
    {
        var preEnabled = PreAdhanSoundCheck.IsChecked == true;
        PreAdhanSoundBox.IsEnabled = preEnabled;
        TestPreAdhanBtn.IsEnabled = preEnabled;
        StopPreAdhanBtn.IsEnabled = preEnabled;
        PreAdhanCustomFilePanel.IsEnabled = preEnabled;

        var iqEnabled = IqamahSoundCheck.IsChecked == true;
        IqamahSoundBox.IsEnabled = iqEnabled;
        TestIqamahBtn.IsEnabled = iqEnabled;
        StopIqamahBtn.IsEnabled = iqEnabled;
        IqamahCustomFilePanel.IsEnabled = iqEnabled;
    }

    private void TestPreAdhanSound_Click(object sender, RoutedEventArgs e)
        => TestSound(PreAdhanSoundStatus, ResolveSoundPath(PreAdhanSoundBox, PreAdhanSoundFileBox));

    private void TestIqamahSound_Click(object sender, RoutedEventArgs e)
        => TestSound(IqamahSoundStatus, ResolveSoundPath(IqamahSoundBox, IqamahSoundFileBox));

    private void TestAdhanVoice_Click(object sender, RoutedEventArgs e)
    {
        var selected = AdhanSoundBox.SelectedValue is AdhanSound adhan ? adhan : AdhanSound.NasserAlQatami;
        if (selected == AdhanSound.None)
        {
            SetSoundStatus(AdhanSoundStatus, "Rem.SoundStatus.None");
            return;
        }

        var file = selected == AdhanSound.Custom
            ? CustomAdhanBox.Text.Trim()
            : AdhanConverter.AdhanSoundToFilePath(selected, CustomAdhanBox.Text.Trim(), isFajr: false);
        TestSound(AdhanSoundStatus, file);
    }

    private void TestCustomStdAdhan_Click(object sender, RoutedEventArgs e)
        => TestSound(AdhanSoundStatus, CustomAdhanBox.Text.Trim());

    private void TestCustomFajrAdhan_Click(object sender, RoutedEventArgs e)
        => TestSound(AdhanSoundStatus, CustomFajrAdhanBox.Text.Trim());

    private void StopTestSound_Click(object sender, RoutedEventArgs e)
    {
        _controller.Audio.Stop();
        var status = ReferenceEquals(sender, StopPreAdhanBtn) ? PreAdhanSoundStatus
            : ReferenceEquals(sender, StopIqamahBtn) ? IqamahSoundStatus
            : AdhanSoundStatus;
        SetSoundStatus(status, "Rem.SoundStatus.Stopped");
    }

    private void TestSound(System.Windows.Controls.TextBlock status, string? path)
    {
        var absolute = string.IsNullOrWhiteSpace(path) ? null : FileHelper.AbsolutePath(path);
        if (absolute is null || !File.Exists(absolute))
        {
            SetSoundStatus(status, "Rem.SoundStatus.FileNotFound", path);
            return;
        }

        if (_controller.Audio.Play(path, "test", loop: false))
        {
            SetSoundStatus(status, "Rem.SoundStatus.Playing");
        }
        else
        {
            SetSoundStatus(status, "Rem.SoundStatus.FileNotFound", path);
        }
    }

    private void SetSoundStatus(System.Windows.Controls.TextBlock status, string key, string? arg = null)
    {
        var lang = LanguageBox.SelectedValue?.ToString();
        status.Text = string.Format(LocalizationService.Get(key, lang), arg ?? string.Empty);
        status.Foreground = key.Contains("FileNotFound") || key.Contains("FileMissing")
            ? StatusBrush(220, 38, 38)
            : key.EndsWith("Playing") ? StatusBrush(5, 150, 105)
            : StatusBrush(100, 116, 139);
        _soundStatusState[status] = (key, arg);
    }

    private static System.Windows.Media.SolidColorBrush StatusBrush(byte r, byte g, byte b)
        => new(System.Windows.Media.Color.FromRgb(r, g, b));

    // --- Alert color picking ---

    private void PickPreAdhanColor_Click(object sender, RoutedEventArgs e)
        => PickColor(hex => _preAdhanColorHex = hex, _preAdhanColorHex);

    private void PickIqamahColor_Click(object sender, RoutedEventArgs e)
        => PickColor(hex => _iqamahColorHex = hex, _iqamahColorHex);

    private void PickPreIqamahColor_Click(object sender, RoutedEventArgs e)
        => PickColor(hex => _preIqamahColorHex = hex, _preIqamahColorHex);

    private void ResetColors_Click(object sender, RoutedEventArgs e)
    {
        _preAdhanColorHex = "#FFD97706";
        _iqamahColorHex = "#FF059669";
        _preIqamahColorHex = "#FFDC2626";
        RefreshSwatches();
    }

    private void PickColor(Action<string> setHex, string currentHex)
    {
        using var dlg = new System.Windows.Forms.ColorDialog
        {
            FullOpen = true,
            Color = ToDrawingColor(currentHex),
            CustomColors = PresetColorHexes.Select(ToBgr).ToArray(),
        };

        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            setHex($"#{dlg.Color.A:X2}{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}");
            RefreshSwatches();
        }
    }

    private static System.Drawing.Color ToDrawingColor(string hex)
    {
        try
        {
            if (System.Windows.Media.ColorConverter.ConvertFromString(hex) is System.Windows.Media.Color c)
                return System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);
        }
        catch { }
        return System.Drawing.Color.FromArgb(255, 217, 119, 6);
    }

    private static int ToBgr(string hex)
    {
        var c = ToDrawingColor(hex);
        return (c.B << 16) | (c.G << 8) | c.R;
    }

    private void RefreshSwatches()
    {
        SetSwatch(PreAdhanSwatchBorder, PreAdhanSwatchText, _preAdhanColorHex);
        SetSwatch(IqamahSwatchBorder, IqamahSwatchText, _iqamahColorHex);
        SetSwatch(PreIqamahSwatchBorder, PreIqamahSwatchText, _preIqamahColorHex);
    }

    private static void SetSwatch(System.Windows.Controls.Border border, System.Windows.Controls.TextBlock text, string hex)
    {
        var color = AppHelpers.ParseColor(hex, System.Windows.Media.Color.FromRgb(217, 119, 6));
        border.Background = new System.Windows.Media.SolidColorBrush(color);
        text.Text = $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
        text.Foreground = color.R * 0.2126 + color.G * 0.7152 + color.B * 0.0722 < 140
            ? System.Windows.Media.Brushes.White
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(15, 23, 42));
    }

    private void ResetAnchor_Click(object sender, RoutedEventArgs e)
    {
        AnchorBox.SelectedValue = PillAnchor.BottomRight;
        _controller.Settings.Appearance.CustomLeft = null;
        _controller.Settings.Appearance.CustomTop = null;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        SaveBtn.IsEnabled = false;
        try
        {
            var s = _controller.Settings;
            var prevServiceKey = (s.Service, s.QchCity, s.LocationDetection, s.CountryCode, s.City, s.Latitude, s.Longitude, s.CalculationMethodId, s.School, s.HighLatitudeMethod);

            var typedCity = CityBox.Text.Trim();
            var selectedCountry = CountryBox.SelectedValue?.ToString() ?? s.CountryCode;

            // If the user typed a new city without picking from search results, resolve coordinates automatically!
            if (!string.IsNullOrWhiteSpace(typedCity) &&
                (!string.Equals(typedCity, _resolvedCity, StringComparison.OrdinalIgnoreCase) || !_coordsResolvedForCity))
            {
                var places = await LocationLookupService.SearchCitiesAsync(typedCity, selectedCountry);
                if (places.Length == 0)
                {
                    places = await LocationLookupService.SearchCitiesAsync(typedCity, null);
                }
                if (places.Length > 0)
                {
                    ApplyPlace(places[0]);
                    typedCity = CityBox.Text.Trim();
                    selectedCountry = CountryBox.SelectedValue?.ToString() ?? selectedCountry;
                }
            }

            s.DisplayLanguage = LanguageBox.SelectedValue?.ToString() ?? "en";
            s.ShortTimePattern = TimePatternBox.SelectedValue?.ToString() ?? "";
            s.CalendarType = CalendarBox.SelectedValue is CalendarType ct ? ct : CalendarType.UmAlQura;
            s.HijriAdjustment = int.TryParse(HijriAdjBox.Text, out var hadj) ? Math.Clamp(hadj, -2, 2) : 0;
            s.LaunchOnWindowsStartup = StartupCheck.IsChecked == true;

            s.Service = ServiceBox.SelectedValue is PrayerTimesService pts ? pts : PrayerTimesService.QCH;
            s.QchCity = QchCityBox.SelectedValue is int qid ? qid : 3;
            s.CalculationMethodId = LocationLookupService.NormalizeMethodId(MethodBox.SelectedValue?.ToString());
            s.School = SchoolBox.SelectedValue is School sch ? sch : School.Standard;
            s.HighLatitudeMethod = HighLatBox.SelectedValue is HighLatitudeMethod hlm ? hlm : HighLatitudeMethod.Default;
            s.LocationDetection = LocationDetectionMode.ByQuery;
            s.CountryCode = selectedCountry;
            s.City = typedCity;
            if (decimal.TryParse(LatBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var lat)) s.Latitude = lat;
            if (decimal.TryParse(LonBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var lon)) s.Longitude = lon;

            // Reminders & Iqamah
            s.GlobalPreAdhanMinutes = int.TryParse(GlobalPreAdhanBox.Text, out var gpa) ? Math.Clamp(gpa, 0, 120) : 10;
            s.EnablePreAdhanSound = PreAdhanSoundCheck.IsChecked == true;
            s.PreAdhanSoundFile = ResolveSoundPath(PreAdhanSoundBox, PreAdhanSoundFileBox);
            s.RepeatPreAdhanSound = RepeatPreAdhanCheck.IsChecked == true;
            s.EnablePreAdhanToast = PreAdhanToastCheck.IsChecked == true;

            s.AdhanSound = AdhanSoundBox.SelectedValue is AdhanSound adhan ? adhan : AdhanSound.NasserAlQatami;
            s.CustomAdhanFile = CustomAdhanBox.Text.Trim();
            s.CustomFajrAdhanFile = CustomFajrAdhanBox.Text.Trim();
            s.EnableAdhanToast = AdhanToastCheck.IsChecked == true;

            s.EnableIqamah = EnableIqamahCheck.IsChecked == true;
            s.GlobalPreIqamahMinutes = int.TryParse(GlobalPreIqamahBox.Text, out var gpi) ? Math.Clamp(gpi, 0, 30) : 2;
            s.EnablePreIqamahSound = PreIqamahSoundCheck.IsChecked == true;
            s.EnableIqamahSound = IqamahSoundCheck.IsChecked == true;
            s.IqamahSoundFile = ResolveSoundPath(IqamahSoundBox, IqamahSoundFileBox);
            s.EnableIqamahToast = IqamahToastCheck.IsChecked == true;

            foreach (var row in _prayerRows)
            {
                var cfg = s.GetPrayer(row.Key);
                cfg.TimeAdjustmentMinutes = Math.Clamp(row.Adjustment, -60, 60);
                cfg.UseGlobalPreAdhan = row.UseGlobalPreAdhan;
                cfg.PreAdhanMinutes = Math.Clamp(row.PreAdhanMinutes, 0, 120);
                cfg.EnableIqamah = row.Key != nameof(PrayerTimes.Shuruq) && row.EnableIqamah;
                cfg.IqamahMinutesAfterAdhan = Math.Clamp(row.IqamahMinutes, 0, 90);
                cfg.UseGlobalPreIqamah = row.UseGlobalPreIqamah;
                cfg.PreIqamahMinutes = Math.Clamp(row.PreIqamahMinutes, 0, 30);
            }

            // Appearance
            s.Appearance.ViewMode = ViewModeBox.SelectedValue is FixedViewMode fvm ? fvm : FixedViewMode.TrayAndMiniPill;
            s.Appearance.PillLayout = PillLayoutBox.SelectedValue is PillLayoutMode plm ? plm : PillLayoutMode.Standard;
            s.Appearance.Anchor = AnchorBox.SelectedValue is PillAnchor pa ? pa : PillAnchor.BottomRight;
            s.Appearance.AutoHideInFullscreen = AutoHideFullscreenCheck.IsChecked == true;
            s.Appearance.ShowPrayerName = ShowNameCheck.IsChecked == true;
            s.Appearance.ShowPrayerTime = ShowTimeCheck.IsChecked == true;
            s.Appearance.ShowCountdown = ShowCountdownCheck.IsChecked == true;
            s.Appearance.ShowSeconds = ShowSecondsCheck.IsChecked == true;
            s.Appearance.ShowIqamahBadge = ShowIqamahBadgeCheck.IsChecked == true;
            s.Appearance.Theme = ThemeBox.SelectedValue is AppThemeMode tm ? tm : AppThemeMode.Auto;
            s.Appearance.FontSize = FontSizeSlider.Value;
            s.Appearance.Opacity = OpacitySlider.Value;
            s.Appearance.CornerRadius = RadiusSlider.Value;
            s.Appearance.PreAdhanColorHex = _preAdhanColorHex;
            s.Appearance.IqamahColorHex = _iqamahColorHex;
            s.Appearance.PreIqamahColorHex = _preIqamahColorHex;

            var nextServiceKey = (s.Service, s.QchCity, s.LocationDetection, s.CountryCode, s.City, s.Latitude, s.Longitude, s.CalculationMethodId, s.School, s.HighLatitudeMethod);
            var serviceChanged = prevServiceKey != nextServiceKey;

            await _controller.ApplySettingsAsync(s, serviceChanged);
            Close();
        }
        finally
        {
            SaveBtn.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        // Restore original language in case user previewed another language
        LocaleManager.Default.Current = string.IsNullOrWhiteSpace(_controller.Settings.DisplayLanguage)
            ? "en"
            : _controller.Settings.DisplayLanguage;
        Close();
    }

    private void CheckUpdates_Click(object sender, RoutedEventArgs e) => UpdateCheckRequested?.Invoke();

    // Test hooks for SettingsWindowSmokeTests (window instantiation + relocalization regression guard).
    internal void ApplyLanguageForTest(string lang) => ApplyLocalization(lang);

    internal System.Windows.Controls.Button CheckUpdatesButtonForTest => CheckUpdatesBtn;

    internal int GetSoundOptionCountForTest(string which) => which == "PreAdhan"
        ? PreAdhanSoundBox.Items.Count
        : IqamahSoundBox.Items.Count;
}
