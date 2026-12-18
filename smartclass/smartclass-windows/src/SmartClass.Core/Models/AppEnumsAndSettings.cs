namespace SmartClass.Core.Models;

public enum LanguageCode
{
    Arabic = 0,
    English = 1
}

public enum AppThemeMode
{
    Dark = 0,
    Light = 1
}

public static class LanguageCodeExtensions
{
    public static string ToIsoCode(this LanguageCode code) => code switch
    {
        LanguageCode.Arabic => "ar",
        LanguageCode.English => "en",
        _ => "ar"
    };

    public static bool IsRightToLeft(this LanguageCode code) => code == LanguageCode.Arabic;

    public static LanguageCode FromIsoCode(string? isoCode) =>
        string.Equals(isoCode?.Trim(), "en", StringComparison.OrdinalIgnoreCase)
            ? LanguageCode.English
            : LanguageCode.Arabic;
}

public sealed class AppSettings
{
    public LanguageCode Language { get; set; } = LanguageCode.Arabic;
    public AppThemeMode Theme { get; set; } = AppThemeMode.Dark;
    public string BoardName { get; set; } = Environment.MachineName;
    public int SignalingPort { get; set; } = 8765;
    public int HttpFilePort { get; set; } = 8766;
    public int DiscoveryPort { get; set; } = 8767;
    public string DefaultPenColorHex { get; set; } = "#38BDF8";
    public double DefaultPenThickness { get; set; } = 4.0;
    public bool AutoStartLocalServer { get; set; } = true;

    public AppSettings Clone() => new()
    {
        Language = Language,
        Theme = Theme,
        BoardName = BoardName,
        SignalingPort = SignalingPort,
        HttpFilePort = HttpFilePort,
        DiscoveryPort = DiscoveryPort,
        DefaultPenColorHex = DefaultPenColorHex,
        DefaultPenThickness = DefaultPenThickness,
        AutoStartLocalServer = AutoStartLocalServer
    };
}
