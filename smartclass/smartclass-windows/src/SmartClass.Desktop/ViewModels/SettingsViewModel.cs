using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartClass.Core.Models;
using SmartClass.Desktop.Services;
using SmartClass.Storage.Repositories;

namespace SmartClass.Desktop.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsRepository _settingsRepository;
    private readonly ThemeManager _themeManager;
    private readonly IDialogService _dialogService;

    public WpfLocalizationService Loc { get; }

    [ObservableProperty]
    private bool _isArabicSelected;

    [ObservableProperty]
    private bool _isEnglishSelected;

    [ObservableProperty]
    private bool _isDarkThemeSelected;

    [ObservableProperty]
    private bool _isLightThemeSelected;

    [ObservableProperty]
    private string _boardName = string.Empty;

    [ObservableProperty]
    private string _signalingPortText = "8765";

    [ObservableProperty]
    private string _httpFilePortText = "8766";

    [ObservableProperty]
    private string _discoveryPortText = "8767";

    [ObservableProperty]
    private bool _autoStartLocalServer = true;

    [ObservableProperty]
    private string _feedbackMessage = string.Empty;

    public SettingsViewModel(
        ISettingsRepository settingsRepository,
        WpfLocalizationService localization,
        ThemeManager themeManager,
        IDialogService dialogService)
    {
        _settingsRepository = settingsRepository;
        Loc = localization;
        _themeManager = themeManager;
        _dialogService = dialogService;

        LoadFromStorage();

        Loc.LanguageChanged += (_, lang) =>
        {
            IsArabicSelected = lang == LanguageCode.Arabic;
            IsEnglishSelected = lang == LanguageCode.English;
        };

        _themeManager.ThemeChanged += (_, theme) =>
        {
            IsDarkThemeSelected = theme == AppThemeMode.Dark;
            IsLightThemeSelected = theme == AppThemeMode.Light;
        };
    }

    public void LoadFromStorage()
    {
        var s = _settingsRepository.Load();
        IsArabicSelected = s.Language == LanguageCode.Arabic;
        IsEnglishSelected = s.Language == LanguageCode.English;
        IsDarkThemeSelected = s.Theme == AppThemeMode.Dark;
        IsLightThemeSelected = s.Theme == AppThemeMode.Light;
        BoardName = s.BoardName;
        SignalingPortText = s.SignalingPort.ToString();
        HttpFilePortText = s.HttpFilePort.ToString();
        DiscoveryPortText = s.DiscoveryPort.ToString();
        AutoStartLocalServer = s.AutoStartLocalServer;
    }

    partial void OnIsArabicSelectedChanged(bool value)
    {
        if (value)
        {
            Loc.SetLanguage(LanguageCode.Arabic);
        }
    }

    partial void OnIsEnglishSelectedChanged(bool value)
    {
        if (value)
        {
            Loc.SetLanguage(LanguageCode.English);
        }
    }

    partial void OnIsDarkThemeSelectedChanged(bool value)
    {
        if (value)
        {
            _themeManager.ApplyTheme(AppThemeMode.Dark);
        }
    }

    partial void OnIsLightThemeSelectedChanged(bool value)
    {
        if (value)
        {
            _themeManager.ApplyTheme(AppThemeMode.Light);
        }
    }

    [RelayCommand]
    private void SaveSettings()
    {
        if (!int.TryParse(SignalingPortText, out int wsPort) ||
            !int.TryParse(HttpFilePortText, out int httpPort) ||
            !int.TryParse(DiscoveryPortText, out int udpPort) ||
            wsPort is < 1024 or > 65535 ||
            httpPort is < 1024 or > 65535 ||
            udpPort is < 1024 or > 65535 ||
            wsPort == httpPort || wsPort == udpPort || httpPort == udpPort)
        {
            _dialogService.ShowError(Loc["Dialog.ErrorTitle"], Loc["Settings.InvalidPortError"]);
            return;
        }

        var settings = _settingsRepository.Load();
        settings.Language = IsEnglishSelected ? LanguageCode.English : LanguageCode.Arabic;
        settings.Theme = IsLightThemeSelected ? AppThemeMode.Light : AppThemeMode.Dark;
        settings.BoardName = string.IsNullOrWhiteSpace(BoardName) ? Environment.MachineName : BoardName.Trim();
        settings.SignalingPort = wsPort;
        settings.HttpFilePort = httpPort;
        settings.DiscoveryPort = udpPort;
        settings.AutoStartLocalServer = AutoStartLocalServer;

        _settingsRepository.Save(settings);
        BoardName = settings.BoardName;
        FeedbackMessage = Loc["Settings.SavedSuccess"];
    }
}
