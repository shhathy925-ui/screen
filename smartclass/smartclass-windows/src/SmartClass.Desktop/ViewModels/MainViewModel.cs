using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartClass.Desktop.Services;

namespace SmartClass.Desktop.ViewModels;

public enum AppSection
{
    Whiteboard,
    Library,
    Pairing,
    Settings
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly ThemeManager _themeManager;

    public WpfLocalizationService Loc { get; }
    public WhiteboardViewModel Whiteboard { get; }
    public LibraryViewModel Library { get; }
    public PairingViewModel Pairing { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    private AppSection _activeSection = AppSection.Whiteboard;

    [ObservableProperty]
    private object _currentSectionViewModel;

    [ObservableProperty]
    private bool _isFullScreen;

    public string FullScreenButtonText => IsFullScreen
        ? Loc["Nav.FullscreenExit"]
        : Loc["Nav.FullscreenEnter"];

    public event EventHandler<bool>? FullScreenChanged;

    public MainViewModel(
        WpfLocalizationService localization,
        ThemeManager themeManager,
        WhiteboardViewModel whiteboard,
        LibraryViewModel library,
        PairingViewModel pairing,
        SettingsViewModel settings)
    {
        Loc = localization;
        _themeManager = themeManager;
        Whiteboard = whiteboard;
        Library = library;
        Pairing = pairing;
        Settings = settings;

        _currentSectionViewModel = Whiteboard;

        Whiteboard.LessonSaved += (_, _) => Library.Refresh();
        Pairing.SessionHistoryUpdated += (_, _) => Library.Refresh();
        Library.LessonOpenRequested += (_, lesson) =>
        {
            Whiteboard.LoadLesson(lesson);
            Navigate(AppSection.Whiteboard);
        };

        Loc.LanguageChanged += (_, _) => OnPropertyChanged(nameof(FullScreenButtonText));
    }

    [RelayCommand]
    private void Navigate(AppSection section)
    {
        ActiveSection = section;
        CurrentSectionViewModel = section switch
        {
            AppSection.Whiteboard => Whiteboard,
            AppSection.Library => Library,
            AppSection.Pairing => Pairing,
            AppSection.Settings => Settings,
            _ => Whiteboard
        };

        if (section == AppSection.Library)
        {
            Library.Refresh();
        }
    }

    [RelayCommand]
    private void SwitchLanguage()
    {
        Loc.ToggleLanguage();
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _themeManager.ToggleTheme();
    }

    [RelayCommand]
    private void ToggleFullScreen()
    {
        IsFullScreen = !IsFullScreen;
        OnPropertyChanged(nameof(FullScreenButtonText));
        FullScreenChanged?.Invoke(this, IsFullScreen);
    }
}
