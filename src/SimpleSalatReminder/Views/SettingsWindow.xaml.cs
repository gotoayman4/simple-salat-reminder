using AwqatSalaat.Data;
using AwqatSalaat.Helpers;
using AwqatSalaat.Services.Methods;
using AwqatSalaat.Services.Nominatim;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using System.Collections.ObjectModel;
using System.Globalization;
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
    private readonly AppController _controller;
    private readonly ObservableCollection<PrayerRowVm> _prayerRows = new();
    private bool _isInitializing = true;
    private bool _coordsResolvedForCity;
    private string _resolvedCity = string.Empty;

    public SettingsWindow(AppController controller)
    {
        _controller = controller;
        InitializeComponent();
        PopulateControls();
        _isInitializing = false;
        ApplyLocalization(_controller.Settings.DisplayLanguage);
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
        CityBox.Text = s.City;
        LatBox.Text = s.Latitude.ToString(CultureInfo.InvariantCulture);
        LonBox.Text = s.Longitude.ToString(CultureInfo.InvariantCulture);
        _resolvedCity = s.City;
        _coordsResolvedForCity = true;
        UpdateLocationSummary();

        BindEnumCombo(ServiceBox, s.Service, s.DisplayLanguage, x => x != PrayerTimesService.CSV);

        MethodBox.ItemsSource = CalculationMethod.AvailableMethods;
        MethodBox.SelectedValue = s.CalculationMethodId;

        BindEnumCombo(SchoolBox, s.School, s.DisplayLanguage);
        BindEnumCombo(HighLatBox, s.HighLatitudeMethod, s.DisplayLanguage);

        // Tab 2
        GlobalPreAdhanBox.Text = s.GlobalPreAdhanMinutes.ToString();
        PreAdhanSoundCheck.IsChecked = s.EnablePreAdhanSound;
        PreAdhanSoundFileBox.Text = s.PreAdhanSoundFile;
        RepeatPreAdhanCheck.IsChecked = s.RepeatPreAdhanSound;
        PreAdhanToastCheck.IsChecked = s.EnablePreAdhanToast;

        BindEnumCombo(AdhanSoundBox, s.AdhanSound, s.DisplayLanguage);
        CustomAdhanBox.Text = s.CustomAdhanFile;
        CustomFajrAdhanBox.Text = s.CustomFajrAdhanFile;
        AdhanToastCheck.IsChecked = s.EnableAdhanToast;

        EnableIqamahCheck.IsChecked = s.EnableIqamah;
        GlobalPreIqamahBox.Text = s.GlobalPreIqamahMinutes.ToString();
        PreIqamahSoundCheck.IsChecked = s.EnablePreIqamahSound;
        IqamahSoundCheck.IsChecked = s.EnableIqamahSound;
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

        PreAdhanColorBox.Text = s.Appearance.PreAdhanColorHex;
        IqamahColorBox.Text = s.Appearance.IqamahColorHex;
        PreIqamahColorBox.Text = s.Appearance.PreIqamahColorHex;
    }

    private static string GetAppVersion()
    {
        var ver = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version;
        return ver is null ? "?" : $"{ver.Major}.{ver.Minor}.{ver.Build}";
    }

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
        RebindEnumCombo<School>(SchoolBox, code);
        RebindEnumCombo<HighLatitudeMethod>(HighLatBox, code);
        RebindEnumCombo<AdhanSound>(AdhanSoundBox, code);
        RebindEnumCombo<FixedViewMode>(ViewModeBox, code);
        RebindEnumCombo<PillLayoutMode>(PillLayoutBox, code);
        RebindEnumCombo<PillAnchor>(AnchorBox, code);
        RebindEnumCombo<AppThemeMode>(ThemeBox, code);
        AdjustDaysLabel.Text = LocalizationService.Get("Gen.AdjustDays", code);
        StartupCheck.Content = LocalizationService.Get("Gen.Startup", code);
        VersionLabel.Text = LocalizationService.Get("Gen.Version", code);
        VersionValueText.Text = GetAppVersion();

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
        MethodLabel.Text = LocalizationService.Get("Svc.Method", code);
        SchoolLabel.Text = LocalizationService.Get("Svc.School", code);
        HighLatLabel.Text = LocalizationService.Get("Svc.HighLat", code);

        // Tab 2
        PreAdhanHeaderText.Text = LocalizationService.Get("Rem.PreAdhanHeader", code);
        DefaultPreAdhanLabel.Text = LocalizationService.Get("Rem.DefaultMin", code);
        ReminderSoundLabel.Text = LocalizationService.Get("Rem.Sound", code);
        PreAdhanSoundCheck.Content = LocalizationService.Get("Rem.PlaySound", code);
        TestPreAdhanBtn.Content = LocalizationService.Get("Common.Test", code);
        RepeatPreAdhanCheck.Content = LocalizationService.Get("Rem.LoopSound", code);
        PreAdhanToastCheck.Content = LocalizationService.Get("Rem.ShowToast", code);

        AdhanHeaderText.Text = LocalizationService.Get("Rem.AdhanHeader", code);
        AdhanVoiceLabel.Text = LocalizationService.Get("Rem.AdhanVoice", code);
        CustomStdLabel.Text = LocalizationService.Get("Rem.CustomStd", code);
        CustomFajrLabel.Text = LocalizationService.Get("Rem.CustomFajr", code);
        BrowseStdBtn.Content = LocalizationService.Get("Common.Browse", code);
        BrowseFajrBtn.Content = LocalizationService.Get("Common.Browse", code);
        AdhanToastCheck.Content = LocalizationService.Get("Rem.AdhanToast", code);

        IqamahHeaderText.Text = LocalizationService.Get("Rem.IqamahHeader", code);
        EnableIqamahCheck.Content = LocalizationService.Get("Rem.EnableIqamah", code);
        PreIqamahLabel.Text = LocalizationService.Get("Rem.PreIqamahMin", code);
        PreIqamahSoundCheck.Content = LocalizationService.Get("Rem.PreIqamahSound", code);
        IqamahSoundLabel.Text = LocalizationService.Get("Rem.IqamahSoundFile", code);
        IqamahSoundCheck.Content = LocalizationService.Get("Rem.PlayAtIqamah", code);
        TestIqamahBtn.Content = LocalizationService.Get("Common.Test", code);
        IqamahToastCheck.Content = LocalizationService.Get("Rem.IqamahToast", code);
        PerPrayerHeaderText.Text = LocalizationService.Get("Rem.PerPrayerHeader", code);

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
            _coordsResolvedForCity = false;
        }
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
                if (!string.IsNullOrWhiteSpace(detected.CountryCode))
                {
                    CountryBox.SelectedValue = detected.CountryCode;
                    MethodBox.SelectedValue = LocationLookupService.SuggestMethodForCountry(detected.CountryCode);
                }

                CityBox.Text = detected.City;
                LatBox.Text = detected.Latitude.ToString(CultureInfo.InvariantCulture);
                LonBox.Text = detected.Longitude.ToString(CultureInfo.InvariantCulture);
                _resolvedCity = detected.City;
                _coordsResolvedForCity = true;
                SearchStatusText.Text = detected.DisplayName;
                UpdateLocationSummary();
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
        LatBox.Text = place.Latitude.ToString(CultureInfo.InvariantCulture);
        LonBox.Text = place.Longitude.ToString(CultureInfo.InvariantCulture);

        if (!string.IsNullOrWhiteSpace(place.Address?.CountryCode))
        {
            var cc = place.Address.CountryCode.ToUpperInvariant();
            CountryBox.SelectedValue = cc;
            MethodBox.SelectedValue = LocationLookupService.SuggestMethodForCountry(cc);
        }

        if (!string.IsNullOrWhiteSpace(place.DisplayName))
        {
            CityBox.Text = place.DisplayName.Split(',')[0].Trim();
        }

        _resolvedCity = CityBox.Text.Trim();
        _coordsResolvedForCity = true;
        UpdateLocationSummary();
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

    private void TestPreAdhanSound_Click(object sender, RoutedEventArgs e)
        => _controller.Audio.Play(PreAdhanSoundFileBox.Text, "test", loop: false);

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

    private void TestIqamahSound_Click(object sender, RoutedEventArgs e)
        => _controller.Audio.Play(IqamahSoundFileBox.Text, "test", loop: false);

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
            var prevServiceKey = (s.Service, s.LocationDetection, s.CountryCode, s.City, s.Latitude, s.Longitude, s.CalculationMethodId, s.School, s.HighLatitudeMethod);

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

            s.Service = ServiceBox.SelectedValue is PrayerTimesService pts ? pts : PrayerTimesService.Local;
            s.CalculationMethodId = MethodBox.SelectedValue?.ToString() ?? "Makkah";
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
            s.PreAdhanSoundFile = PreAdhanSoundFileBox.Text.Trim();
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
            s.IqamahSoundFile = IqamahSoundFileBox.Text.Trim();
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
            s.Appearance.PreAdhanColorHex = PreAdhanColorBox.Text.Trim();
            s.Appearance.IqamahColorHex = IqamahColorBox.Text.Trim();
            s.Appearance.PreIqamahColorHex = PreIqamahColorBox.Text.Trim();

            var nextServiceKey = (s.Service, s.LocationDetection, s.CountryCode, s.City, s.Latitude, s.Longitude, s.CalculationMethodId, s.School, s.HighLatitudeMethod);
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
}
