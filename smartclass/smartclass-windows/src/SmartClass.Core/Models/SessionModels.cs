using System.Text.Json.Serialization;

namespace SmartClass.Core.Models;

public enum ConnectionState
{
    Stopped = 0,
    WaitingForDevice = 1,
    Authenticating = 2,
    Connected = 3,
    Reconnecting = 4,
    Error = 5
}

public enum NetworkErrorCode
{
    None = 0,
    NoLocalNetworkAdapter = 1,
    PortAlreadyInUse = 2,
    FirewallOrPermissionDenied = 3,
    InvalidSessionPin = 4,
    SessionLockedOut = 5,
    ClientHeartbeatTimeout = 6,
    ProtocolMismatch = 7,
    UnexpectedServerFailure = 8
}

public sealed class ConnectedClientInfo
{
    public string DeviceId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string RemoteIpAddress { get; set; } = string.Empty;
    public DateTimeOffset ConnectedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastHeartbeatUtc { get; set; } = DateTimeOffset.UtcNow;
    public long LastRttMs { get; set; }
}

public sealed class PairingQrPayload
{
    [JsonPropertyName("v")]
    public int Version { get; set; } = 1;

    [JsonPropertyName("host")]
    public string HostIp { get; set; } = string.Empty;

    [JsonPropertyName("wsPort")]
    public int WsPort { get; set; } = 8765;

    [JsonPropertyName("httpPort")]
    public int HttpPort { get; set; } = 8766;

    [JsonPropertyName("discoveryPort")]
    public int DiscoveryPort { get; set; } = 8767;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = string.Empty;

    [JsonPropertyName("pin")]
    public string Pin { get; set; } = string.Empty;

    [JsonPropertyName("boardName")]
    public string BoardName { get; set; } = string.Empty;
}

public sealed class SessionRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string SessionId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string DeviceIp { get; set; } = string.Empty;
    public DateTimeOffset StartedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndedUtc { get; set; }
    public string EndReason { get; set; } = string.Empty;
}
