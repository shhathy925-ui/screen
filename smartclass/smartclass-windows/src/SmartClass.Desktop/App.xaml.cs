using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SmartClass.Desktop.Services;
using SmartClass.Desktop.ViewModels;
using SmartClass.Desktop.Views;
using SmartClass.Networking.Services;
using SmartClass.Pdf.Services;
using SmartClass.Storage.Database;
using SmartClass.Storage.Repositories;

namespace SmartClass.Desktop;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Initialize local SQLite database
        var database = _serviceProvider.GetRequiredService<SmartClassDatabase>();
        database.InitializeSchema();

        // Apply persisted theme (defaults to Deep Navy Dark)
        var themeManager = _serviceProvider.GetRequiredService<ThemeManager>();
        var settingsRepo = _serviceProvider.GetRequiredService<ISettingsRepository>();
        var savedSettings = settingsRepo.Load();
        themeManager.ApplyTheme(savedSettings.Theme, persist: false);

        // Apply persisted language (defaults to Arabic RTL)
        var localization = _serviceProvider.GetRequiredService<WpfLocalizationService>();
        localization.SetLanguage(savedSettings.Language, persist: false);

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is not null)
        {
            try
            {
                var pairingVm = _serviceProvider.GetRequiredService<PairingViewModel>();
                pairingVm.StopServer();
            }
            catch
            {
                // Ignore shutdown errors
            }

            _serviceProvider.Dispose();
        }

        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Storage (100% local SQLite)
        services.AddSingleton(_ => new SmartClassDatabase());
        services.AddSingleton<ISettingsRepository, SqliteSettingsRepository>();
        services.AddSingleton<ILessonRepository, SqliteLessonRepository>();
        services.AddSingleton<ISessionRepository, SqliteSessionRepository>();

        // Offline PDF & Networking
        services.AddSingleton<IPdfDocumentService, PdfDocumentService>();
        services.AddSingleton<ILocalNetworkInspector, LocalNetworkInspector>();
        services.AddSingleton<LocalSessionSecurity>();
        services.AddSingleton<QrPairingService>();
        services.AddSingleton<LocalSignalingServer>();
        services.AddSingleton<UdpDiscoveryBeacon>();

        // Desktop UI Services
        services.AddSingleton<WpfLocalizationService>();
        services.AddSingleton<ThemeManager>();
        services.AddSingleton<IDialogService, WpfDialogService>();

        // ViewModels
        services.AddSingleton<WhiteboardViewModel>();
        services.AddSingleton<LibraryViewModel>();
        services.AddSingleton<PairingViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();

        // Main Window
        services.AddSingleton<MainWindow>();
    }
}
