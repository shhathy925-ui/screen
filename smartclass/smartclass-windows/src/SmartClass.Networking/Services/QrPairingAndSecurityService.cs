using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using QRCoder;
using SmartClass.Core.Models;
using SmartClass.Core.Protocol;

namespace SmartClass.Networking.Services;

public sealed class LocalSessionSecurity
{
    private const int MaxFailedAttempts = 5;
    private readonly object _gate = new();
    private int _failedAttempts;

    public string SessionId { get; private set; } = string.Empty;
    public string SessionPin { get; private set; } = string.Empty;
    public bool IsLockedOut
    {
        get
        {
            lock (_gate)
            {
                return _failedAttempts >= MaxFailedAttempts;
            }
        }
    }

    public LocalSessionSecurity()
    {
        RegenerateSession();
    }

    public void RegenerateSession()
    {
        lock (_gate)
        {
            SessionId = Guid.NewGuid().ToString("D");
            int numericPin = RandomNumberGenerator.GetInt32(100000, 1000000);
            SessionPin = numericPin.ToString("D6");
            _failedAttempts = 0;
        }
    }

    public NetworkErrorCode ValidateCredentials(string? sessionId, string? pin)
    {
        lock (_gate)
        {
            if (_failedAttempts >= MaxFailedAttempts)
            {
                return NetworkErrorCode.SessionLockedOut;
            }

            if (string.IsNullOrWhiteSpace(sessionId) || string.IsNullOrWhiteSpace(pin))
            {
                _failedAttempts++;
                return NetworkErrorCode.InvalidSessionPin;
            }

            bool sessionMatches = ConstantTimeEquals(SessionId, sessionId.Trim());
            bool pinMatches = ConstantTimeEquals(SessionPin, pin.Trim());

            if (!sessionMatches || !pinMatches)
            {
                _failedAttempts++;
                return _failedAttempts >= MaxFailedAttempts
                    ? NetworkErrorCode.SessionLockedOut
                    : NetworkErrorCode.InvalidSessionPin;
            }

            _failedAttempts = 0;
            return NetworkErrorCode.None;
        }
    }

    private static bool ConstantTimeEquals(string expected, string provided)
    {
        byte[] a = Encoding.UTF8.GetBytes(expected);
        byte[] b = Encoding.UTF8.GetBytes(provided);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}

public sealed class QrPairingService
{
    public PairingQrPayload CreatePayload(
        string hostIp,
        AppSettings settings,
        string sessionId,
        string pin)
    {
        return new PairingQrPayload
        {
            Version = 1,
            HostIp = hostIp,
            WsPort = settings.SignalingPort,
            HttpPort = settings.HttpFilePort,
            DiscoveryPort = settings.DiscoveryPort,
            SessionId = sessionId,
            Pin = pin,
            BoardName = string.IsNullOrWhiteSpace(settings.BoardName) ? Environment.MachineName : settings.BoardName
        };
    }

    public string SerializePayload(PairingQrPayload payload)
    {
        return JsonSerializer.Serialize(payload, ProtocolSerializer.JsonOptions);
    }

    public bool TryParsePayload(string json, out PairingQrPayload? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<PairingQrPayload>(json, ProtocolSerializer.JsonOptions);
            if (parsed is null
                || parsed.Version != 1
                || string.IsNullOrWhiteSpace(parsed.HostIp)
                || string.IsNullOrWhiteSpace(parsed.SessionId)
                || string.IsNullOrWhiteSpace(parsed.Pin))
            {
                return false;
            }

            payload = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Generates a crisp offline PNG QR code using QRCoder without external dependencies.
    /// </summary>
    public byte[] GenerateQrPngBytes(PairingQrPayload payload, int pixelsPerModule = 10)
    {
        string content = SerializePayload(payload);
        using var generator = new QRCodeGenerator();
        using var qrData = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var pngQr = new PngByteQRCode(qrData);
        return pngQr.GetGraphic(
            pixelsPerModule,
            darkColorRgba: new byte[] { 11, 25, 44, 255 },      // SMARTCLASS Deep Navy #0B192C
            lightColorRgba: new byte[] { 255, 255, 255, 255 }); // Crisp White #FFFFFF
    }
}
