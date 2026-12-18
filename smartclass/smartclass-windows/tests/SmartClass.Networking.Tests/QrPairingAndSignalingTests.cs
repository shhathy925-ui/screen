using System.Net.WebSockets;
using System.Text;
using SmartClass.Core.Models;
using SmartClass.Core.Protocol;
using SmartClass.Networking.Services;
using Xunit;

namespace SmartClass.Networking.Tests;

public sealed class QrPairingAndSignalingTests
{
    [Fact]
    public void QrPairingService_SerializesParsesAndGeneratesValidPngBytes()
    {
        var security = new LocalSessionSecurity();
        var qrService = new QrPairingService();
        var settings = new AppSettings
        {
            BoardName = "Room-101-Board",
            SignalingPort = 8765,
            HttpFilePort = 8766,
            DiscoveryPort = 8767
        };

        var payload = qrService.CreatePayload("192.168.137.1", settings, security.SessionId, security.SessionPin);
        string json = qrService.SerializePayload(payload);

        Assert.True(qrService.TryParsePayload(json, out var parsed));
        Assert.NotNull(parsed);
        Assert.Equal("192.168.137.1", parsed!.HostIp);
        Assert.Equal(security.SessionPin, parsed.Pin);
        Assert.Equal("Room-101-Board", parsed.BoardName);

        byte[] png = qrService.GenerateQrPngBytes(payload);
        Assert.True(png.Length > 100);
        // Verify PNG magic signature: 89 50 4E 47
        Assert.Equal(0x89, png[0]);
        Assert.Equal(0x50, png[1]);
        Assert.Equal(0x4E, png[2]);
        Assert.Equal(0x47, png[3]);
    }

    [Fact]
    public void LocalSessionSecurity_ValidatesPin_AndLocksOutAfterRepeatedFailures()
    {
        var security = new LocalSessionSecurity();

        Assert.Equal(NetworkErrorCode.None, security.ValidateCredentials(security.SessionId, security.SessionPin));

        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(NetworkErrorCode.InvalidSessionPin, security.ValidateCredentials(security.SessionId, "000000"));
        }

        Assert.Equal(NetworkErrorCode.SessionLockedOut, security.ValidateCredentials(security.SessionId, "000000"));
        Assert.True(security.IsLockedOut);

        security.RegenerateSession();
        Assert.False(security.IsLockedOut);
        Assert.Equal(NetworkErrorCode.None, security.ValidateCredentials(security.SessionId, security.SessionPin));
    }

    [Fact]
    public async Task LocalSignalingServer_AuthenticatesClientAndRepliesToPingOffline()
    {
        var security = new LocalSessionSecurity();
        await using var server = new LocalSignalingServer(security);

        int testPort = Random.Shared.Next(18000, 28000);
        var (started, errorCode, detail) = server.Start(testPort, "Test-Smartboard", bindLoopbackOnlyForTests: true);
        Assert.True(started, $"Failed to start local signaling server: {errorCode} {detail}");

        using var client = new ClientWebSocket();
        await client.ConnectAsync(new Uri($"ws://127.0.0.1:{testPort}/signal/"), CancellationToken.None);

        // 1. Send AUTH_REQUEST with valid PIN
        string authJson = ProtocolSerializer.SerializeEnvelope(
            ProtocolMessageTypes.AuthRequest,
            security.SessionId,
            1,
            new AuthRequestPayload
            {
                DeviceId = "tablet-test-1",
                DeviceName = "Samsung Galaxy Tab S9",
                Pin = security.SessionPin
            });
        await client.SendAsync(Encoding.UTF8.GetBytes(authJson), WebSocketMessageType.Text, true, CancellationToken.None);

        var recvBuf = new byte[8192];
        var authRespRes = await client.ReceiveAsync(recvBuf, CancellationToken.None);
        string authRespStr = Encoding.UTF8.GetString(recvBuf, 0, authRespRes.Count);

        Assert.True(ProtocolSerializer.TryDeserializeEnvelope(authRespStr, out var authEnv));
        Assert.Equal(ProtocolMessageTypes.AuthSuccess, authEnv!.Type);

        // 2. Send PING and verify PONG
        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string pingJson = ProtocolSerializer.SerializeEnvelope(
            ProtocolMessageTypes.Ping,
            security.SessionId,
            2,
            new HeartbeatPayload { ClientSentUtcMs = nowMs });
        await client.SendAsync(Encoding.UTF8.GetBytes(pingJson), WebSocketMessageType.Text, true, CancellationToken.None);

        var pongRes = await client.ReceiveAsync(recvBuf, CancellationToken.None);
        string pongStr = Encoding.UTF8.GetString(recvBuf, 0, pongRes.Count);

        Assert.True(ProtocolSerializer.TryDeserializeEnvelope(pongStr, out var pongEnv));
        Assert.Equal(ProtocolMessageTypes.Pong, pongEnv!.Type);

        await client.CloseAsync(WebSocketCloseStatus.NormalClosure, "test_done", CancellationToken.None);
        server.Stop();
    }
}
