using System.Text.Json;
using System.Text.Json.Serialization;
using SmartClass.Core.Models;

namespace SmartClass.Core.Protocol;

public static class ProtocolMessageTypes
{
    // Session & Health
    public const string AuthRequest = "AUTH_REQUEST";
    public const string AuthSuccess = "AUTH_SUCCESS";
    public const string AuthError = "AUTH_ERROR";
    public const string Ping = "PING";
    public const string Pong = "PONG";
    public const string SessionEnd = "SESSION_END";

    // WebRTC Signaling (Phase 4/5)
    public const string SdpOffer = "SDP_OFFER";
    public const string SdpAnswer = "SDP_ANSWER";
    public const string IceCandidate = "ICE_CANDIDATE";

    // Screen Sharing Control (Phase 5)
    public const string StreamStarted = "STREAM_STARTED";
    public const string StreamPaused = "STREAM_PAUSED";
    public const string StreamResumed = "STREAM_RESUMED";
    public const string StreamStopped = "STREAM_STOPPED";
    public const string StreamQualityChanged = "STREAM_QUALITY_CHANGED";

    // Whiteboard Sync (Phase 6)
    public const string StrokeAdd = "STROKE_ADD";
    public const string StrokeRemove = "STROKE_REMOVE";
    public const string ShapeAdd = "SHAPE_ADD";
    public const string ShapeRemove = "SHAPE_REMOVE";
    public const string ImageAdd = "IMAGE_ADD";
    public const string CanvasUndo = "CANVAS_UNDO";
    public const string CanvasRedo = "CANVAS_REDO";
    public const string CanvasClear = "CANVAS_CLEAR";

    // Remote Control & Classroom (Phase 6/7)
    public const string PageNavigate = "PAGE_NAVIGATE";
    public const string RemoteToolSelect = "REMOTE_TOOL_SELECT";
    public const string PresentationCommand = "PRESENTATION_COMMAND";
    public const string DocumentUploaded = "DOCUMENT_UPLOADED";
}

public sealed class ProtocolEnvelope
{
    [JsonPropertyName("v")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = string.Empty;

    [JsonPropertyName("seq")]
    public long Sequence { get; set; }

    [JsonPropertyName("timestampUtcMs")]
    public long TimestampUtcMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    [JsonPropertyName("payload")]
    public JsonElement Payload { get; set; }
}

public sealed class AuthRequestPayload
{
    [JsonPropertyName("deviceId")]
    public string DeviceId { get; set; } = string.Empty;

    [JsonPropertyName("deviceName")]
    public string DeviceName { get; set; } = string.Empty;

    [JsonPropertyName("pin")]
    public string Pin { get; set; } = string.Empty;

    [JsonPropertyName("appVersion")]
    public string AppVersion { get; set; } = "1.0.0";
}

public sealed class AuthResultPayload
{
    [JsonPropertyName("accepted")]
    public bool Accepted { get; set; }

    [JsonPropertyName("boardName")]
    public string BoardName { get; set; } = string.Empty;

    [JsonPropertyName("errorCode")]
    public NetworkErrorCode ErrorCode { get; set; } = NetworkErrorCode.None;
}

public sealed class HeartbeatPayload
{
    [JsonPropertyName("clientSentUtcMs")]
    public long ClientSentUtcMs { get; set; }
}

public sealed class PageNavigatePayload
{
    [JsonPropertyName("pageIndex")]
    public int PageIndex { get; set; }

    [JsonPropertyName("delta")]
    public int Delta { get; set; }
}

public sealed class PresentationCommandPayload
{
    [JsonPropertyName("command")]
    public string Command { get; set; } = string.Empty; // NEXT, PREV, FULLSCREEN_TOGGLE
}

public sealed class DocumentUploadedPayload
{
    [JsonPropertyName("fileName")]
    public string FileName { get; set; } = string.Empty;

    [JsonPropertyName("mimeType")]
    public string MimeType { get; set; } = string.Empty;

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    [JsonPropertyName("localServerPath")]
    public string LocalServerPath { get; set; } = string.Empty;
}

public static class ProtocolSerializer
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string SerializeEnvelope<TPayload>(
        string messageType,
        string sessionId,
        long sequence,
        TPayload payload)
    {
        var payloadElement = JsonSerializer.SerializeToElement(payload, JsonOptions);
        var envelope = new ProtocolEnvelope
        {
            Version = 1,
            Type = messageType,
            SessionId = sessionId,
            Sequence = sequence,
            TimestampUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Payload = payloadElement
        };
        return JsonSerializer.Serialize(envelope, JsonOptions);
    }

    public static bool TryDeserializeEnvelope(string json, out ProtocolEnvelope? envelope)
    {
        envelope = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<ProtocolEnvelope>(json, JsonOptions);
            if (parsed is null || parsed.Version != 1 || string.IsNullOrWhiteSpace(parsed.Type))
            {
                return false;
            }

            envelope = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static TPayload? DeserializePayload<TPayload>(ProtocolEnvelope envelope)
    {
        if (envelope.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return default;
        }

        try
        {
            return envelope.Payload.Deserialize<TPayload>(JsonOptions);
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
