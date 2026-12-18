using Microsoft.Data.Sqlite;

namespace SmartClass.Storage.Database;

public sealed class SmartClassDatabase
{
    public string DatabasePath { get; }
    public string AssetsDirectory { get; }
    private readonly string _connectionString;

    public SmartClassDatabase(string? customRootDirectory = null)
    {
        string rootDir = string.IsNullOrWhiteSpace(customRootDirectory)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SMARTCLASS")
            : customRootDirectory;

        Directory.CreateDirectory(rootDir);
        AssetsDirectory = Path.Combine(rootDir, "Assets");
        Directory.CreateDirectory(AssetsDirectory);

        DatabasePath = Path.Combine(rootDir, "smartclass.db");
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    public SqliteConnection CreateOpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL;";
        pragmaCmd.ExecuteNonQuery();

        return connection;
    }

    public void InitializeSchema()
    {
        using var connection = CreateOpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS app_settings (
                key TEXT PRIMARY KEY,
                value TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS lessons (
                id TEXT PRIMARY KEY,
                title TEXT NOT NULL,
                subject TEXT NOT NULL DEFAULT '',
                created_utc TEXT NOT NULL,
                updated_utc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS lesson_pages (
                id TEXT PRIMARY KEY,
                lesson_id TEXT NOT NULL,
                page_index INTEGER NOT NULL,
                aspect_ratio REAL NOT NULL DEFAULT 1.7777777778,
                background_image_path TEXT NULL,
                source_pdf_path TEXT NULL,
                source_pdf_page_number INTEGER NULL,
                background_color_hex TEXT NOT NULL,
                strokes_json TEXT NOT NULL,
                shapes_json TEXT NOT NULL,
                images_json TEXT NOT NULL,
                FOREIGN KEY (lesson_id) REFERENCES lessons(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS idx_lesson_pages_lesson_idx
                ON lesson_pages(lesson_id, page_index);

            CREATE TABLE IF NOT EXISTS session_history (
                id TEXT PRIMARY KEY,
                session_id TEXT NOT NULL,
                device_name TEXT NOT NULL,
                device_ip TEXT NOT NULL,
                started_utc TEXT NOT NULL,
                ended_utc TEXT NULL,
                end_reason TEXT NOT NULL DEFAULT ''
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public string CopyAssetIntoLessonFolder(string lessonId, string sourceFilePath)
    {
        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException("Asset file not found.", sourceFilePath);
        }

        string lessonAssetDir = Path.Combine(AssetsDirectory, lessonId);
        Directory.CreateDirectory(lessonAssetDir);

        string extension = Path.GetExtension(sourceFilePath);
        string destFileName = $"{Guid.NewGuid():N}{extension}";
        string destPath = Path.Combine(lessonAssetDir, destFileName);
        File.Copy(sourceFilePath, destPath, overwrite: true);
        return destPath;
    }
}
