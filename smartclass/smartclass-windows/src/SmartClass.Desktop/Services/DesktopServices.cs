using System.ComponentModel;
using System.Windows;
using Microsoft.Win32;
using SmartClass.Core.Localization;
using SmartClass.Core.Models;
using SmartClass.Storage.Repositories;

namespace SmartClass.Desktop.Services;

/// <summary>
/// Runtime reactive localization provider supporting instant Arabic (RTL) and English (LTR)
/// switching across every open WPF view, persisted in SQLite.
/// </summary>
public sealed class WpfLocalizationService : INotifyPropertyChanged
{
    private readonly ISettingsRepository _settingsRepository;
    private LanguageCode _currentLanguage;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<LanguageCode>? LanguageChanged;

    public WpfLocalizationService(ISettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
        _currentLanguage = _settingsRepository.Load().Language;
    }

    public LanguageCode CurrentLanguage => _currentLanguage;

    public FlowDirection CurrentFlowDirection =>
        _currentLanguage.IsRightToLeft() ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public bool IsArabic => _currentLanguage == LanguageCode.Arabic;
    public bool IsEnglish => _currentLanguage == LanguageCode.English;

    public string this[string key] => LocalizationCatalog.Get(_currentLanguage, key);

    public string Format(string key, params object[] args) =>
        LocalizationCatalog.Format(_currentLanguage, key, args);

    public string GetError(NetworkErrorCode errorCode, string? detail = null) =>
        LocalizationCatalog.GetErrorString(_currentLanguage, errorCode, detail);

    public string GetConnectionState(ConnectionState state) =>
        LocalizationCatalog.GetConnectionStateString(_currentLanguage, state);

    public void SetLanguage(LanguageCode language, bool persist = true)
    {
        if (_currentLanguage == language)
        {
            return;
        }

        _currentLanguage = language;

        if (persist)
        {
            var settings = _settingsRepository.Load();
            settings.Language = language;
            _settingsRepository.Save(settings);
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentFlowDirection)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsArabic)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnglish)));
        LanguageChanged?.Invoke(this, language);
    }

    public void ToggleLanguage()
    {
        SetLanguage(_currentLanguage == LanguageCode.Arabic ? LanguageCode.English : LanguageCode.Arabic);
    }
}

public sealed class ThemeManager
{
    private readonly ISettingsRepository _settingsRepository;
    public AppThemeMode CurrentTheme { get; private set; }

    public event EventHandler<AppThemeMode>? ThemeChanged;

    public ThemeManager(ISettingsRepository settingsRepository)
    {
        _settingsRepository = settingsRepository;
        CurrentTheme = _settingsRepository.Load().Theme;
    }

    public void ApplyTheme(AppThemeMode theme, bool persist = true)
    {
        CurrentTheme = theme;

        if (Application.Current is not null)
        {
            string uriPath = theme == AppThemeMode.Light
                ? "Themes/LightTheme.xaml"
                : "Themes/DarkTheme.xaml";

            var newDict = new ResourceDictionary
            {
                Source = new Uri(uriPath, UriKind.Relative)
            };

            var merged = Application.Current.Resources.MergedDictionaries;
            var existingTheme = merged.FirstOrDefault(d =>
                d.Source is not null &&
                (d.Source.OriginalString.Contains("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.Contains("LightTheme.xaml", StringComparison.OrdinalIgnoreCase)));

            if (existingTheme is not null)
            {
                int index = merged.IndexOf(existingTheme);
                merged[index] = newDict;
            }
            else
            {
                merged.Insert(0, newDict);
            }
        }

        if (persist)
        {
            var settings = _settingsRepository.Load();
            settings.Theme = theme;
            _settingsRepository.Save(settings);
        }

        ThemeChanged?.Invoke(this, theme);
    }

    public void ToggleTheme()
    {
        ApplyTheme(CurrentTheme == AppThemeMode.Dark ? AppThemeMode.Light : AppThemeMode.Dark);
    }
}

public interface IDialogService
{
    string? ShowOpenFileDialog(string filter, string title);
    string? ShowSaveFileDialog(string filter, string defaultFileName, string title);
    bool ShowConfirmation(string title, string message);
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
}

public sealed class WpfDialogService : IDialogService
{
    private readonly WpfLocalizationService _localization;

    public WpfDialogService(WpfLocalizationService localization)
    {
        _localization = localization;
    }

    public string? ShowOpenFileDialog(string filter, string title)
    {
        var dialog = new OpenFileDialog
        {
            Filter = filter,
            Title = title,
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowSaveFileDialog(string filter, string defaultFileName, string title)
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter,
            FileName = defaultFileName,
            Title = title,
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public bool ShowConfirmation(string title, string message)
    {
        var options = _localization.IsArabic
            ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign
            : MessageBoxOptions.None;

        var result = MessageBox.Show(
            message,
            title,
            MessageBoxButton.OKCancel,
            MessageBoxImage.Question,
            MessageBoxResult.Cancel,
            options);

        return result == MessageBoxResult.OK;
    }

    public void ShowError(string title, string message)
    {
        var options = _localization.IsArabic
            ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign
            : MessageBoxOptions.None;

        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK, options);
    }

    public void ShowInfo(string title, string message)
    {
        var options = _localization.IsArabic
            ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign
            : MessageBoxOptions.None;

        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, options);
    }
}
