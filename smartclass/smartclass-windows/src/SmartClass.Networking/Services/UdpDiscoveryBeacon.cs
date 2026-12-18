using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using SmartClass.Core.Models;
using SmartClass.Core.Protocol;

namespace SmartClass.Networking.Services;

/// <summary>
/// Offline UDP LAN discovery responder. Listens on the configured discovery port (default 8767)
/// for "SMARTCLASS_DISCOVER_V1" probes from Android tablets and replies with board metadata (never the PIN).
/// </summary>
public sealed class UdpDiscoveryBeacon : IAsyncDisposable
{
    public const string DiscoveryProbeToken = "SMARTCLASS_DISCOVER_V1";

    private UdpClient? _udpClient;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;

    public bool IsRunning => _udpClient is not null;

    public void Start(int discoveryPort, Func<string> getHostIp, Func<AppSettings> getSettings)
    {
        Stop();

        _udpClient = new UdpClient(new IPEndPoint(IPAddress.Any, discoveryPort));
        _udpClient.EnableBroadcast = true;
        _cts = new CancellationTokenSource();

        _listenTask = Task.Run(() => ListenLoopAsync(_udpClient, getHostIp, getSettings, _cts.Token));
    }

    public void Stop()
    {
        try
        {
            _cts?.Cancel();
            _udpClient?.Close();
            _udpClient?.Dispose();
        }
        catch
        {
            // Ignore shutdown socket errors
        }
        finally
        {
            _udpClient = null;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private static async Task ListenLoopAsync(
        UdpClient client,
        Func<string> getHostIp,
        Func<AppSettings> getSettings,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var result = await client.ReceiveAsync(cancellationToken);
                string message = Encoding.UTF8.GetString(result.Buffer).Trim();
                if (!string.Equals(message, DiscoveryProbeToken, StringComparison.Ordinal))
                {
                    continue;
                }

                var settings = getSettings();
                var announcement = new
                {
                    v = 1,
                    boardName = settings.BoardName,
                    host = getHostIp(),
                    wsPort = settings.SignalingPort,
                    httpPort = settings.HttpFilePort
                };

                byte[] replyBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(announcement, ProtocolSerializer.JsonOptions));
                await client.SendAsync(replyBytes, result.RemoteEndPoint, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
                // Transient UDP packet error: keep listening
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        Stop();
        if (_listenTask is not null)
        {
            try
            {
                await _listenTask;
            }
            catch
            {
                // Ignore cancellation
            }
        }
    }
}
