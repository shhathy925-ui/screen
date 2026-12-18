using System.Net;
using System.Net.WebSockets;
using System.Text;
using SmartClass.Core.Models;
using SmartClass.Core.Protocol;

namespace SmartClass.Networking.Services;

public sealed record SignalingMessageEventArgs(ProtocolEnvelope Envelope, ConnectedClientInfo Client);
public sealed record ConnectionStatusChangedEventArgs(ConnectionState State, NetworkErrorCode ErrorCode, string? Detail = null);

/// <summary>
/// Embedded local-network WebSocket signaling server for SMARTCLASS Windows.
/// Operates 100% offline over classroom Wi-Fi or Windows Mobile Hotspot.
/// </summary>
public sealed class LocalSignalingServer : IAsyncDisposable
{
    private const int HeartbeatTimeoutSeconds = 6;

    private readonly LocalSessionSecurity _security;
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    private HttpListener? _listener;
    private CancellationTokenSource? _serverCts;
    private Task? _acceptLoopTask;
    private Task? _watchdogTask;

    private WebSocket? _activeSocket;
    private ConnectedClientInfo? _activeClient;
    private long _outboundSeq;
    private string _boardName = Environment.MachineName;

    public ConnectionState State { get; private set; } = ConnectionState.Stopped;
    public ConnectedClientInfo? ActiveClient => _activeClient;
    public bool IsRunning => _listener is { IsListening: true };

    public event EventHandler<ConnectionStatusChangedEventArgs>? StatusChanged;
    public event EventHandler<ConnectedClientInfo>? ClientConnected;
    public event EventHandler<string>? ClientDisconnected;
    public event EventHandler<SignalingMessageEventArgs>? MessageReceived;

    public LocalSignalingServer(LocalSessionSecurity security)
    {
        _security = security;
    }

    public (bool Started, NetworkErrorCode ErrorCode, string? ErrorDetail) Start(
        int port,
        string boardName,
        bool bindLoopbackOnlyForTests = false)
    {
        Stop();
        _boardName = string.IsNullOrWhiteSpace(boardName) ? Environment.MachineName : boardName;

        string prefix = bindLoopbackOnlyForTests
            ? $"http://127.0.0.1:{port}/signal/"
            : $"http://+:{port}/signal/";

        var listener = new HttpListener();
        listener.Prefixes.Add(prefix);

        try
        {
            listener.Start();
        }
        catch (HttpListenerException ex) when (ex.ErrorCode == 5)
        {
            // Access Denied (URLACL missing on Windows when binding '+' without reservation)
            listener.Close();
            SetStatus(ConnectionState.Error, NetworkErrorCode.FirewallOrPermissionDenied, ex.Message);
            return (false, NetworkErrorCode.FirewallOrPermissionDenied, ex.Message);
        }
        catch (HttpListenerException ex) when (ex.ErrorCode is 183 or 32 or 48 or 98)
        {
            listener.Close();
            SetStatus(ConnectionState.Error, NetworkErrorCode.PortAlreadyInUse, ex.Message);
            return (false, NetworkErrorCode.PortAlreadyInUse, ex.Message);
        }
        catch (Exception ex)
        {
            listener.Close();
            SetStatus(ConnectionState.Error, NetworkErrorCode.UnexpectedServerFailure, ex.Message);
            return (false, NetworkErrorCode.UnexpectedServerFailure, ex.Message);
        }

        _listener = listener;
        _serverCts = new CancellationTokenSource();
        SetStatus(ConnectionState.WaitingForDevice, NetworkErrorCode.None);

        _acceptLoopTask = Task.Run(() => AcceptLoopAsync(listener, _serverCts.Token));
        _watchdogTask = Task.Run(() => HeartbeatWatchdogLoopAsync(_serverCts.Token));

        return (true, NetworkErrorCode.None, null);
    }

    public void Stop()
    {
        try
        {
            _serverCts?.Cancel();
        }
        catch
        {
            // Ignore
        }

        DisconnectActiveClientInternal("server_stopped", notifyWaiting: false);

        try
        {
            _listener?.Stop();
            _listener?.Close();
        }
        catch
        {
            // Ignore shutdown errors
        }
        finally
        {
            _listener = null;
            _serverCts?.Dispose();
            _serverCts = null;
            SetStatus(ConnectionState.Stopped, NetworkErrorCode.None);
        }
    }

    public async Task DisconnectClientAsync(string reason = "disconnected_by_teacher")
    {
        if (_activeSocket is { State: WebSocketState.Open })
        {
            try
            {
                await SendEnvelopeAsync(ProtocolMessageTypes.SessionEnd, new { reason });
                await _activeSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, reason, CancellationToken.None);
            }
            catch
            {
                // Ignore close transport errors
            }
        }

        DisconnectActiveClientInternal(reason, notifyWaiting: IsRunning);
    }

    public async Task<bool> SendEnvelopeAsync<TPayload>(string messageType, TPayload payload, CancellationToken cancellationToken = default)
    {
        var socket = _activeSocket;
        if (socket is null || socket.State != WebSocketState.Open)
        {
            return false;
        }

        long seq = Interlocked.Increment(ref _outboundSeq);
        string json = ProtocolSerializer.SerializeEnvelope(messageType, _security.SessionId, seq, payload);
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            if (socket.State != WebSocketState.Open)
            {
                return false;
            }

            await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task AcceptLoopAsync(HttpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync().WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            if (!context.Request.IsWebSocketRequest)
            {
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                context.Response.Close();
                continue;
            }

            _ = Task.Run(() => HandleWebSocketClientAsync(context, cancellationToken), cancellationToken);
        }
    }

    private async Task HandleWebSocketClientAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        WebSocketContext wsContext;
        try
        {
            wsContext = await context.AcceptWebSocketAsync(subProtocol: null);
        }
        catch
        {
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.Close();
            return;
        }

        var socket = wsContext.WebSocket;
        string remoteIp = context.Request.RemoteEndPoint?.Address.ToString() ?? "unknown";
        SetStatus(ConnectionState.Authenticating, NetworkErrorCode.None);

        var buffer = new byte[64 * 1024];
        bool authenticated = false;

        try
        {
            while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                string? rawMessage = await ReceiveFullTextMessageAsync(socket, buffer, cancellationToken);
                if (rawMessage is null)
                {
                    break;
                }

                if (!ProtocolSerializer.TryDeserializeEnvelope(rawMessage, out var envelope) || envelope is null)
                {
                    if (!authenticated)
                    {
                        await SendRawEnvelopeToSocketAsync(
                            socket,
                            ProtocolMessageTypes.AuthError,
                            _security.SessionId,
                            new AuthResultPayload
                            {
                                Accepted = false,
                                BoardName = _boardName,
                                ErrorCode = NetworkErrorCode.ProtocolMismatch
                            },
                            cancellationToken);
                        break;
                    }
                    continue;
                }

                if (!authenticated)
                {
                    if (!string.Equals(envelope.Type, ProtocolMessageTypes.AuthRequest, StringComparison.Ordinal))
                    {
                        break;
                    }

                    var authReq = ProtocolSerializer.DeserializePayload<AuthRequestPayload>(envelope);
                    var validationError = _security.ValidateCredentials(envelope.SessionId, authReq?.Pin);
                    if (validationError != NetworkErrorCode.None)
                    {
                        await SendRawEnvelopeToSocketAsync(
                            socket,
                            ProtocolMessageTypes.AuthError,
                            _security.SessionId,
                            new AuthResultPayload
                            {
                                Accepted = false,
                                BoardName = _boardName,
                                ErrorCode = validationError
                            },
                            cancellationToken);
                        SetStatus(ConnectionState.WaitingForDevice, validationError);
                        await socket.CloseAsync(WebSocketCloseStatus.PolicyViolation, "auth_failed", CancellationToken.None);
                        return;
                    }

                    // Replace any stale connection
                    DisconnectActiveClientInternal("replaced_by_new_connection", notifyWaiting: false);

                    var clientInfo = new ConnectedClientInfo
                    {
                        DeviceId = authReq?.DeviceId ?? Guid.NewGuid().ToString("N"),
                        DeviceName = string.IsNullOrWhiteSpace(authReq?.DeviceName) ? "Android Tablet" : authReq.DeviceName,
                        RemoteIpAddress = remoteIp,
                        ConnectedUtc = DateTimeOffset.UtcNow,
                        LastHeartbeatUtc = DateTimeOffset.UtcNow
                    };

                    _activeSocket = socket;
                    _activeClient = clientInfo;
                    authenticated = true;

                    await SendEnvelopeAsync(
                        ProtocolMessageTypes.AuthSuccess,
                        new AuthResultPayload
                        {
                            Accepted = true,
                            BoardName = _boardName,
                            ErrorCode = NetworkErrorCode.None
                        },
                        cancellationToken);

                    SetStatus(ConnectionState.Connected, NetworkErrorCode.None);
                    ClientConnected?.Invoke(this, clientInfo);
                    continue;
                }

                // Authenticated session traffic
                if (_activeClient is not null)
                {
                    _activeClient.LastHeartbeatUtc = DateTimeOffset.UtcNow;
                }

                if (string.Equals(envelope.Type, ProtocolMessageTypes.Ping, StringComparison.Ordinal))
                {
                    var ping = ProtocolSerializer.DeserializePayload<HeartbeatPayload>(envelope);
                    if (_activeClient is not null && ping is not null)
                    {
                        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        _activeClient.LastRttMs = Math.Max(0, nowMs - ping.ClientSentUtcMs);
                    }

                    await SendEnvelopeAsync(
                        ProtocolMessageTypes.Pong,
                        new HeartbeatPayload { ClientSentUtcMs = ping?.ClientSentUtcMs ?? 0 },
                        cancellationToken);
                    continue;
                }

                if (string.Equals(envelope.Type, ProtocolMessageTypes.SessionEnd, StringComparison.Ordinal))
                {
                    break;
                }

                if (_activeClient is not null)
                {
                    MessageReceived?.Invoke(this, new SignalingMessageEventArgs(envelope, _activeClient));
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
        catch (WebSocketException)
        {
            // Peer abruptly disconnected
        }
        finally
        {
            if (authenticated && ReferenceEquals(_activeSocket, socket))
            {
                DisconnectActiveClientInternal("client_disconnected", notifyWaiting: IsRunning);
            }
            else if (!authenticated && IsRunning && State == ConnectionState.Authenticating)
            {
                SetStatus(ConnectionState.WaitingForDevice, NetworkErrorCode.None);
            }

            socket.Dispose();
        }
    }

    private async Task HeartbeatWatchdogLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            var client = _activeClient;
            if (client is null)
            {
                continue;
            }

            if ((DateTimeOffset.UtcNow - client.LastHeartbeatUtc).TotalSeconds > HeartbeatTimeoutSeconds)
            {
                SetStatus(ConnectionState.WaitingForDevice, NetworkErrorCode.ClientHeartbeatTimeout);
                DisconnectActiveClientInternal("heartbeat_timeout", notifyWaiting: false);
            }
        }
    }

    private static async Task<string?> ReceiveFullTextMessageAsync(
        WebSocket socket,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        using var ms = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            ms.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
            {
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }

    private static async Task SendRawEnvelopeToSocketAsync<TPayload>(
        WebSocket socket,
        string type,
        string sessionId,
        TPayload payload,
        CancellationToken cancellationToken)
    {
        string json = ProtocolSerializer.SerializeEnvelope(type, sessionId, 0, payload);
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        if (socket.State == WebSocketState.Open)
        {
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
        }
    }

    private void DisconnectActiveClientInternal(string reason, bool notifyWaiting)
    {
        var previousClient = _activeClient;
        var previousSocket = _activeSocket;

        _activeClient = null;
        _activeSocket = null;

        try
        {
            previousSocket?.Abort();
        }
        catch
        {
            // Ignore
        }

        if (previousClient is not null)
        {
            ClientDisconnected?.Invoke(this, reason);
        }

        if (notifyWaiting)
        {
            SetStatus(ConnectionState.WaitingForDevice, NetworkErrorCode.None);
        }
    }

    private void SetStatus(ConnectionState state, NetworkErrorCode errorCode, string? detail = null)
    {
        State = state;
        StatusChanged?.Invoke(this, new ConnectionStatusChangedEventArgs(state, errorCode, detail));
    }

    public async ValueTask DisposeAsync()
    {
        Stop();
        if (_acceptLoopTask is not null)
        {
            try { await _acceptLoopTask; } catch { }
        }
        if (_watchdogTask is not null)
        {
            try { await _watchdogTask; } catch { }
        }
        _sendLock.Dispose();
    }
}
