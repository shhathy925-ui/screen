using System.Text.Json;
using SmartClass.Core.Models;
using SmartClass.Core.Protocol;
using SmartClass.Storage.Database;

namespace SmartClass.Storage.Repositories;

public interface ILessonRepository
{
    void SaveLesson(Lesson lesson);
    Lesson? GetLessonById(string lessonId);
    IReadOnlyList<LessonSummary> ListLessons(string? searchQuery = null);
    bool DeleteLesson(string lessonId);
}

public interface ISessionRepository
{
    void RecordSessionStart(SessionRecord record);
    void RecordSessionEnd(string recordId, DateTimeOffset endedUtc, string endReason);
    IReadOnlyList<SessionRecord> GetRecentSessions(int limit = 30);
}

public sealed class SqliteLessonRepository : ILessonRepository
{
    private readonly SmartClassDatabase _database;

    public SqliteLessonRepository(SmartClassDatabase database)
    {
        _database = database;
    }

    public void SaveLesson(Lesson lesson)
    {
        ArgumentNullException.ThrowIfNull(lesson);

        lesson.UpdatedUtc = DateTimeOffset.UtcNow;
        if (string.IsNullOrWhiteSpace(lesson.Id))
        {
            lesson.Id = Guid.NewGuid().ToString("N");
        }

        using var conn = _database.CreateOpenConnection();
        using var tx = conn.BeginTransaction();

        using (var upsertLesson = conn.CreateCommand())
        {
            upsertLesson.Transaction = tx;
            upsertLesson.CommandText = """
                INSERT INTO lessons (id, title, subject, created_utc, updated_utc)
                VALUES ($id, $title, $subject, $created_utc, $updated_utc)
                ON CONFLICT(id) DO UPDATE SET
                    title = excluded.title,
                    subject = excluded.subject,
                    updated_utc = excluded.updated_utc;
                """;
            upsertLesson.Parameters.AddWithValue("$id", lesson.Id);
            upsertLesson.Parameters.AddWithValue("$title", lesson.Title);
            upsertLesson.Parameters.AddWithValue("$subject", lesson.Subject);
            upsertLesson.Parameters.AddWithValue("$created_utc", lesson.CreatedUtc.ToString("O"));
            upsertLesson.Parameters.AddWithValue("$updated_utc", lesson.UpdatedUtc.ToString("O"));
            upsertLesson.ExecuteNonQuery();
        }

        using (var deletePages = conn.CreateCommand())
        {
            deletePages.Transaction = tx;
            deletePages.CommandText = "DELETE FROM lesson_pages WHERE lesson_id = $lesson_id;";
            deletePages.Parameters.AddWithValue("$lesson_id", lesson.Id);
            deletePages.ExecuteNonQuery();
        }

        for (int i = 0; i < lesson.Pages.Count; i++)
        {
            var page = lesson.Pages[i];
            page.PageIndex = i;
            if (string.IsNullOrWhiteSpace(page.Id))
            {
                page.Id = Guid.NewGuid().ToString("N");
            }

            using var insertPage = conn.CreateCommand();
            insertPage.Transaction = tx;
            insertPage.CommandText = """
                INSERT INTO lesson_pages (
                    id, lesson_id, page_index, aspect_ratio, background_image_path,
                    source_pdf_path, source_pdf_page_number, background_color_hex,
                    strokes_json, shapes_json, images_json
                ) VALUES (
                    $id, $lesson_id, $page_index, $aspect_ratio, $bg_img,
                    $pdf_path, $pdf_page, $bg_color,
                    $strokes_json, $shapes_json, $images_json
                );
                """;
            insertPage.Parameters.AddWithValue("$id", page.Id);
            insertPage.Parameters.AddWithValue("$lesson_id", lesson.Id);
            insertPage.Parameters.AddWithValue("$page_index", page.PageIndex);
            insertPage.Parameters.AddWithValue("$aspect_ratio", page.AspectRatio > 0.1 ? page.AspectRatio : 16.0 / 9.0);
            insertPage.Parameters.AddWithValue("$bg_img", (object?)page.BackgroundImagePath ?? DBNull.Value);
            insertPage.Parameters.AddWithValue("$pdf_path", (object?)page.SourcePdfPath ?? DBNull.Value);
            insertPage.Parameters.AddWithValue("$pdf_page", (object?)page.SourcePdfPageNumber ?? DBNull.Value);
            insertPage.Parameters.AddWithValue("$bg_color", page.BackgroundColorHex);
            insertPage.Parameters.AddWithValue("$strokes_json", JsonSerializer.Serialize(page.Strokes, ProtocolSerializer.JsonOptions));
            insertPage.Parameters.AddWithValue("$shapes_json", JsonSerializer.Serialize(page.Shapes, ProtocolSerializer.JsonOptions));
            insertPage.Parameters.AddWithValue("$images_json", JsonSerializer.Serialize(page.Images, ProtocolSerializer.JsonOptions));
            insertPage.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public Lesson? GetLessonById(string lessonId)
    {
        using var conn = _database.CreateOpenConnection();
        Lesson? lesson = null;

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT id, title, subject, created_utc, updated_utc FROM lessons WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", lessonId);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                lesson = new Lesson
                {
                    Id = reader.GetString(0),
                    Title = reader.GetString(1),
                    Subject = reader.GetString(2),
                    CreatedUtc = DateTimeOffset.Parse(reader.GetString(3)),
                    UpdatedUtc = DateTimeOffset.Parse(reader.GetString(4))
                };
            }
        }

        if (lesson is null)
        {
            return null;
        }

        using (var pagesCmd = conn.CreateCommand())
        {
            pagesCmd.CommandText = """
                SELECT id, page_index, aspect_ratio, background_image_path, source_pdf_path,
                       source_pdf_page_number, background_color_hex,
                       strokes_json, shapes_json, images_json
                FROM lesson_pages
                WHERE lesson_id = $lesson_id
                ORDER BY page_index ASC;
                """;
            pagesCmd.Parameters.AddWithValue("$lesson_id", lessonId);

            using var reader = pagesCmd.ExecuteReader();
            while (reader.Read())
            {
                var page = new LessonPage
                {
                    Id = reader.GetString(0),
                    PageIndex = reader.GetInt32(1),
                    AspectRatio = reader.GetDouble(2),
                    BackgroundImagePath = reader.IsDBNull(3) ? null : reader.GetString(3),
                    SourcePdfPath = reader.IsDBNull(4) ? null : reader.GetString(4),
                    SourcePdfPageNumber = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                    BackgroundColorHex = reader.GetString(6),
                    Strokes = JsonSerializer.Deserialize<List<VectorStroke>>(reader.GetString(7), ProtocolSerializer.JsonOptions) ?? new(),
                    Shapes = JsonSerializer.Deserialize<List<VectorShape>>(reader.GetString(8), ProtocolSerializer.JsonOptions) ?? new(),
                    Images = JsonSerializer.Deserialize<List<CanvasImageItem>>(reader.GetString(9), ProtocolSerializer.JsonOptions) ?? new()
                };
                lesson.Pages.Add(page);
            }
        }

        return lesson;
    }

    public IReadOnlyList<LessonSummary> ListLessons(string? searchQuery = null)
    {
        var results = new List<LessonSummary>();
        using var conn = _database.CreateOpenConnection();
        using var cmd = conn.CreateCommand();

        if (string.IsNullOrWhiteSpace(searchQuery))
        {
            cmd.CommandText = """
                SELECT l.id, l.title, l.subject, l.created_utc, l.updated_utc,
                       (SELECT COUNT(*) FROM lesson_pages p WHERE p.lesson_id = l.id) AS page_count
                FROM lessons l
                ORDER BY l.updated_utc DESC;
                """;
        }
        else
        {
            cmd.CommandText = """
                SELECT l.id, l.title, l.subject, l.created_utc, l.updated_utc,
                       (SELECT COUNT(*) FROM lesson_pages p WHERE p.lesson_id = l.id) AS page_count
                FROM lessons l
                WHERE l.title LIKE $q OR l.subject LIKE $q
                ORDER BY l.updated_utc DESC;
                """;
            cmd.Parameters.AddWithValue("$q", $"%{searchQuery.Trim()}%");
        }

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new LessonSummary
            {
                Id = reader.GetString(0),
                Title = reader.GetString(1),
                Subject = reader.GetString(2),
                CreatedUtc = DateTimeOffset.Parse(reader.GetString(3)),
                UpdatedUtc = DateTimeOffset.Parse(reader.GetString(4)),
                PageCount = reader.GetInt32(5)
            });
        }

        return results;
    }

    public bool DeleteLesson(string lessonId)
    {
        using var conn = _database.CreateOpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM lessons WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", lessonId);
        int affected = cmd.ExecuteNonQuery();

        string lessonAssets = Path.Combine(_database.AssetsDirectory, lessonId);
        if (affected > 0 && Directory.Exists(lessonAssets))
        {
            try
            {
                Directory.Delete(lessonAssets, recursive: true);
            }
            catch
            {
                // Non-fatal if an image handle is still releasing
            }
        }

        return affected > 0;
    }
}

public sealed class SqliteSessionRepository : ISessionRepository
{
    private readonly SmartClassDatabase _database;

    public SqliteSessionRepository(SmartClassDatabase database)
    {
        _database = database;
    }

    public void RecordSessionStart(SessionRecord record)
    {
        using var conn = _database.CreateOpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO session_history (id, session_id, device_name, device_ip, started_utc, ended_utc, end_reason)
            VALUES ($id, $session_id, $device_name, $device_ip, $started_utc, $ended_utc, $end_reason);
            """;
        cmd.Parameters.AddWithValue("$id", record.Id);
        cmd.Parameters.AddWithValue("$session_id", record.SessionId);
        cmd.Parameters.AddWithValue("$device_name", record.DeviceName);
        cmd.Parameters.AddWithValue("$device_ip", record.DeviceIp);
        cmd.Parameters.AddWithValue("$started_utc", record.StartedUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$ended_utc", record.EndedUtc.HasValue ? record.EndedUtc.Value.ToString("O") : DBNull.Value);
        cmd.Parameters.AddWithValue("$end_reason", record.EndReason);
        cmd.ExecuteNonQuery();
    }

    public void RecordSessionEnd(string recordId, DateTimeOffset endedUtc, string endReason)
    {
        using var conn = _database.CreateOpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE session_history
            SET ended_utc = $ended_utc, end_reason = $end_reason
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", recordId);
        cmd.Parameters.AddWithValue("$ended_utc", endedUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$end_reason", endReason);
        cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<SessionRecord> GetRecentSessions(int limit = 30)
    {
        var results = new List<SessionRecord>();
        using var conn = _database.CreateOpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, session_id, device_name, device_ip, started_utc, ended_utc, end_reason
            FROM session_history
            ORDER BY started_utc DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$limit", limit);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new SessionRecord
            {
                Id = reader.GetString(0),
                SessionId = reader.GetString(1),
                DeviceName = reader.GetString(2),
                DeviceIp = reader.GetString(3),
                StartedUtc = DateTimeOffset.Parse(reader.GetString(4)),
                EndedUtc = reader.IsDBNull(5) ? null : DateTimeOffset.Parse(reader.GetString(5)),
                EndReason = reader.GetString(6)
            });
        }

        return results;
    }
}
