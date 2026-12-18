using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartClass.Core.Models;
using SmartClass.Desktop.Services;
using SmartClass.Networking.Services;
using SmartClass.Storage.Repositories;

namespace SmartClass.Desktop.ViewModels;

public sealed partial class PairingViewModel : ObservableObject
{
    private readonly ILocalNetworkInspector _networkInspector;
    private readonly LocalSessionSecurity _security;
    private readonly QrPairingService _qrService;
    private readonly LocalSignalingServer _signalingServer;
    private readonly UdpDiscoveryBeacon _discoveryBeacon;
    private readonly ISettingsRepository _settingsRepository;
    private readonly ISessionRepository _sessionRepository;

    private string? _activeSessionRecordId;

    public WpfLocalizationService Loc { get; }

    [ObservableProperty]
    private ConnectionState _connectionState = ConnectionState.Stopped;

    [ObservableProperty]
    private string _boardIp = "—";

    [ObservableProperty]
    private int _wsPort = 8765;

    [ObservableProperty]
    private int _httpPort = 8766;

    [ObservableProperty]
    private string _sessionPin = "------";

    [ObservableProperty]
    private BitmapImage? _qrCodeImage;

    [ObservableProperty]
    private ConnectedClientInfo? _connectedClient;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isServerRunning;

    public string ConnectionStateDisplay => Loc.GetConnectionState(ConnectionState);
    public string LatencyDisplay => ConnectedClient is null
        ? string.Empty
        : Loc.Format("Pairing.LatencyLabel", ConnectedClient.LastRttMs);

    public event EventHandler? SessionHistoryUpdated;

    public PairingViewModel(
        ILocalNetworkInspector networkInspector,
        LocalSessionSecurity security,
        QrPairingService qrService,
        LocalSignalingServer signalingServer,
        UdpDiscoveryBeacon discoveryBeacon,
        ISettingsRepository settingsRepository,
        ISessionRepository sessionRepository,
        WpfLocalizationService localization)
    {
        _networkInspector = networkInspector;
        _security = security;
        _qrService = qrService;
        _signalingServer = signalingServer;
        _discoveryBeacon = discoveryBeacon;
        _settingsRepository = settingsRepository;
        _sessionRepository = sessionRepository;
        Loc = localization;

        _signalingServer.StatusChanged += OnSignalingStatusChanged;
        _signalingServer.ClientConnected += OnClientConnected;
        _signalingServer.ClientDisconnected += OnClientDisconnected;
        Loc.LanguageChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(ConnectionStateDisplay));
            OnPropertyChanged(nameof(LatencyDisplay));
        };

        var settings = _settingsRepository.Load();
        WsPort = settings.SignalingPort;
        HttpPort = settings.HttpFilePort;
        if (settings.AutoStartLocalServer)
        {
            StartServer();
        }
    }

    [RelayCommand]
    public void StartServer()
    {
        ErrorMessage = string.Empty;
        var settings = _settingsRepository.Load();
        WsPort = settings.SignalingPort;
        HttpPort = settings.HttpFilePort;

        string? ip = _networkInspector.GetPreferredLocalIpv4Address();
        if (string.IsNullOrWhiteSpace(ip))
        {
            BoardIp = "—";
            QrCodeImage = null;
            IsServerRunning = false;
            ConnectionState = ConnectionState.Error;
            ErrorMessage = Loc.GetError(NetworkErrorCode.NoLocalNetworkAdapter);
            OnPropertyChanged(nameof(ConnectionStateDisplay));
            return;
        }

        BoardIp = ip;
        var (started, errorCode, detail) = _signalingServer.Start(settings.SignalingPort, settings.BoardName);
        if (!started)
        {
            IsServerRunning = false;
            QrCodeImage = null;
            ErrorMessage = Loc.GetError(errorCode, detail);
            return;
        }

        try
        {
            _discoveryBeacon.Start(settings.DiscoveryPort, () => BoardIp, () => _settingsRepository.Load());
        }
        catch
        {
            // UDP discovery is a convenience alongside QR pairing; signaling remains active
        }

        IsServerRunning = true;
        RefreshQrVisual(settings);
    }

    [RelayCommand]
    public void StopServer()
    {
        _discoveryBeacon.Stop();
        _signalingServer.Stop();
        IsServerRunning = false;
        QrCodeImage = null;
        ConnectedClient = null;
        ErrorMessage = string.Empty;
        ConnectionState = ConnectionState.Stopped;
        OnPropertyChanged(nameof(ConnectionStateDisplay));
    }

    [RelayCommand]
    private void RegeneratePin()
    {
        _security.RegenerateSession();
        ErrorMessage = string.Empty;
        if (IsServerRunning)
        {
            RefreshQrVisual(_settingsRepository.Load());
        }
        else
        {
            SessionPin = _security.SessionPin;
        }
    }

    [RelayCommand]
    private async Task DisconnectClientAsync()
    {
        await _signalingServer.DisconnectClientAsync("disconnected_by_teacher");
    }

    private void RefreshQrVisual(AppSettings settings)
    {
        SessionPin = _security.SessionPin;
        var payload = _qrService.CreatePayload(BoardIp, settings, _security.SessionId, _security.SessionPin);
        byte[] pngBytes = _qrService.GenerateQrPngBytes(payload, pixelsPerModule: 10);

        using var ms = new MemoryStream(pngBytes);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();
        QrCodeImage = bmp;
    }

    private void OnSignalingStatusChanged(object? sender, ConnectionStatusChangedEventArgs e)
    {
        RunOnUiThread(() =>
        {
            ConnectionState = e.State;
            OnPropertyChanged(nameof(ConnectionStateDisplay));
            ErrorMessage = e.ErrorCode != NetworkErrorCode.None
                ? Loc.GetError(e.ErrorCode, e.Detail)
                : string.Empty;
        });
    }

    private void OnClientConnected(object? sender, ConnectedClientInfo client)
    {
        var record = new SessionRecord
        {
            SessionId = _security.SessionId,
            DeviceName = client.DeviceName,
            DeviceIp = client.RemoteIpAddress,
            StartedUtc = client.ConnectedUtc
        };
        _activeSessionRecordId = record.Id;
        _sessionRepository.RecordSessionStart(record);

        RunOnUiThread(() =>
        {
            ConnectedClient = client;
            OnPropertyChanged(nameof(LatencyDisplay));
            SessionHistoryUpdated?.Invoke(this, EventArgs.Empty);
        });
    }

    private void OnClientDisconnected(object? sender, string reason)
    {
        if (!string.IsNullOrWhiteSpace(_activeSessionRecordId))
        {
            _sessionRepository.RecordSessionEnd(_activeSessionRecordId, DateTimeOffset.UtcNow, reason);
            _activeSessionRecordId = null;
        }

        RunOnUiThread(() =>
        {
            ConnectedClient = null;
            OnPropertyChanged(nameof(LatencyDisplay));
            SessionHistoryUpdated?.Invoke(this, EventArgs.Empty);
        });
    }

    private static void RunOnUiThread(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            if (dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.BeginInvoke(action);
            }
        }
        else
        {
            action();
        }
    }
}
