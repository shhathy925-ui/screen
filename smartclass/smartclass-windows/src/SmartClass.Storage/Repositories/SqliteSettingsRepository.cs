using System.Globalization;
using Microsoft.Data.Sqlite;
using SmartClass.Core.Models;
using SmartClass.Storage.Database;

namespace SmartClass.Storage.Repositories;

public interface ISettingsRepository
{
    AppSettings Load();
    void Save(AppSettings settings);
}

public sealed class SqliteSettingsRepository : ISettingsRepository
{
    private readonly SmartClassDatabase _database;

    public SqliteSettingsRepository(SmartClassDatabase database)
    {
        _database = database;
    }

    public AppSettings Load()
    {
        var settings = new AppSettings();
        using var conn = _database.CreateOpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT key, value FROM app_settings;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string key = reader.GetString(0);
            string value = reader.GetString(1);

            switch (key)
            {
                case "language":
                    settings.Language = LanguageCodeExtensions.FromIsoCode(value);
                    break;
                case "theme":
                    if (Enum.TryParse<AppThemeMode>(value, ignoreCase: true, out var theme))
                    {
                        settings.Theme = theme;
                    }
                    break;
                case "board_name":
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        settings.BoardName = value;
                    }
                    break;
                case "signaling_port":
                    if (int.TryParse(value, out int wsPort) && wsPort is >= 1024 and <= 65535)
                    {
                        settings.SignalingPort = wsPort;
                    }
                    break;
                case "http_file_port":
                    if (int.TryParse(value, out int httpPort) && httpPort is >= 1024 and <= 65535)
                    {
                        settings.HttpFilePort = httpPort;
                    }
                    break;
                case "discovery_port":
                    if (int.TryParse(value, out int udpPort) && udpPort is >= 1024 and <= 65535)
                    {
                        settings.DiscoveryPort = udpPort;
                    }
                    break;
                case "default_pen_color":
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        settings.DefaultPenColorHex = value;
                    }
                    break;
                case "default_pen_thickness":
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double thickness))
                    {
                        settings.DefaultPenThickness = Math.Clamp(thickness, 1.0, 32.0);
                    }
                    break;
                case "auto_start_server":
                    if (bool.TryParse(value, out bool autoStart))
                    {
                        settings.AutoStartLocalServer = autoStart;
                    }
                    break;
            }
        }

        return settings;
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        using var conn = _database.CreateOpenConnection();
        using var tx = conn.BeginTransaction();

        Upsert(conn, tx, "language", settings.Language.ToIsoCode());
        Upsert(conn, tx, "theme", settings.Theme.ToString());
        Upsert(conn, tx, "board_name", settings.BoardName.Trim());
        Upsert(conn, tx, "signaling_port", settings.SignalingPort.ToString(CultureInfo.InvariantCulture));
        Upsert(conn, tx, "http_file_port", settings.HttpFilePort.ToString(CultureInfo.InvariantCulture));
        Upsert(conn, tx, "discovery_port", settings.DiscoveryPort.ToString(CultureInfo.InvariantCulture));
        Upsert(conn, tx, "default_pen_color", settings.DefaultPenColorHex);
        Upsert(conn, tx, "default_pen_thickness", settings.DefaultPenThickness.ToString(CultureInfo.InvariantCulture));
        Upsert(conn, tx, "auto_start_server", settings.AutoStartLocalServer.ToString());

        tx.Commit();
    }

    private static void Upsert(SqliteConnection conn, SqliteTransaction tx, string key, string value)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO app_settings (key, value)
            VALUES ($key, $value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        cmd.Parameters.AddWithValue("$key", key);
        cmd.Parameters.AddWithValue("$value", value);
        cmd.ExecuteNonQuery();
    }
}
