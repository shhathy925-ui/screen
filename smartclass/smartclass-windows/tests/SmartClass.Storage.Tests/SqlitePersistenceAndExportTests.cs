using SmartClass.Core.Models;
using SmartClass.Pdf.Services;
using SmartClass.Storage.Database;
using SmartClass.Storage.Repositories;
using Xunit;

namespace SmartClass.Storage.Tests;

public sealed class SqlitePersistenceAndExportTests : IDisposable
{
    private readonly string _tempDir;
    private readonly SmartClassDatabase _db;

    public SqlitePersistenceAndExportTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"smartclass_test_{Guid.NewGuid():N}");
        _db = new SmartClassDatabase(_tempDir);
        _db.InitializeSchema();
    }

    [Fact]
    public void Settings_PersistLanguageThemeAndPorts_AcrossApplicationRestart()
    {
        var repo1 = new SqliteSettingsRepository(_db);
        // Fresh DB defaults to Arabic RTL + Dark theme
        var initial = repo1.Load();
        Assert.Equal(LanguageCode.Arabic, initial.Language);
        Assert.Equal(AppThemeMode.Dark, initial.Theme);

        // User switches to English + Light + custom board name
        initial.Language = LanguageCode.English;
        initial.Theme = AppThemeMode.Light;
        initial.BoardName = "Lab-Board-3B";
        initial.SignalingPort = 9001;
        repo1.Save(initial);

        // Simulate full application restart with a fresh database handle + repository
        var restartedDb = new SmartClassDatabase(_tempDir);
        restartedDb.InitializeSchema();
        var repo2 = new SqliteSettingsRepository(restartedDb);
        var reloaded = repo2.Load();

        Assert.Equal(LanguageCode.English, reloaded.Language);
        Assert.Equal(AppThemeMode.Light, reloaded.Theme);
        Assert.Equal("Lab-Board-3B", reloaded.BoardName);
        Assert.Equal(9001, reloaded.SignalingPort);
    }

    [Fact]
    public void Lessons_SaveLoadSearchAndDelete_PreservesPagesStrokesAndShapes()
    {
        var lessonRepo = new SqliteLessonRepository(_db);
        var lesson = Lesson.CreateBlank("الفيزياء — قوانين نيوتن", "#0F1E36");
        lesson.Subject = "الفيزياء";
        lesson.Pages[0].Strokes.Add(new VectorStroke
        {
            ColorHex = "#38BDF8",
            NormalizedThickness = 0.005,
            Points = [new StrokePoint(0.1, 0.2, 0.7), new StrokePoint(0.8, 0.4, 0.8)]
        });
        lesson.Pages[0].Shapes.Add(new VectorShape
        {
            ShapeType = ShapeType.Arrow,
            ColorHex = "#FACC15",
            StartX = 0.2,
            StartY = 0.3,
            EndX = 0.7,
            EndY = 0.3
        });

        lessonRepo.SaveLesson(lesson);

        var list = lessonRepo.ListLessons("نيوتن");
        Assert.Single(list);
        Assert.Equal(1, list[0].PageCount);

        var loaded = lessonRepo.GetLessonById(lesson.Id);
        Assert.NotNull(loaded);
        Assert.Equal("الفيزياء — قوانين نيوتن", loaded!.Title);
        Assert.Single(loaded.Pages);
        Assert.Equal(16.0 / 9.0, loaded.Pages[0].AspectRatio, precision: 3);
        Assert.Single(loaded.Pages[0].Strokes);
        Assert.Equal(2, loaded.Pages[0].Strokes[0].Points.Count);
        Assert.Single(loaded.Pages[0].Shapes);
        Assert.Equal(ShapeType.Arrow, loaded.Pages[0].Shapes[0].ShapeType);

        Assert.True(lessonRepo.DeleteLesson(lesson.Id));
        Assert.Null(lessonRepo.GetLessonById(lesson.Id));
    }

    [Fact]
    public void TryReadPngAspectRatio_ParsesValidPngIhdrHeader()
    {
        // Minimal 24-byte PNG header declaring 1600x900 (aspect ratio = 16/9)
        byte[] fakePngHeader =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // PNG signature
            0x00, 0x00, 0x00, 0x0D,                         // IHDR length
            0x49, 0x48, 0x44, 0x52,                         // "IHDR"
            0x00, 0x00, 0x06, 0x40,                         // Width = 1600
            0x00, 0x00, 0x03, 0x84                          // Height = 900
        ];
        string pngPath = Path.Combine(_tempDir, "ihdr_test.png");
        File.WriteAllBytes(pngPath, fakePngHeader);

        double? ratio = PdfDocumentService.TryReadPngAspectRatio(pngPath);
        Assert.NotNull(ratio);
        Assert.Equal(1600.0 / 900.0, ratio!.Value, precision: 4);
    }

    [Fact]
    public async Task PdfExport_GeneratesValidNonEmptyPdfFileOffline()
    {
        var pdfService = new PdfDocumentService();
        var lesson = Lesson.CreateBlank("Geometry Lesson", "#FFFFFF");
        lesson.Pages[0].AspectRatio = 1.4142; // A4 landscape
        lesson.Pages[0].Strokes.Add(new VectorStroke
        {
            ColorHex = "#0284C7",
            NormalizedThickness = 0.004,
            Points = [new StrokePoint(0.1, 0.1), new StrokePoint(0.9, 0.9)]
        });
        lesson.Pages[0].Shapes.Add(new VectorShape
        {
            ShapeType = ShapeType.Rectangle,
            ColorHex = "#EF4444",
            StartX = 0.2,
            StartY = 0.2,
            EndX = 0.6,
            EndY = 0.5
        });

        string outputPdf = Path.Combine(_tempDir, "exported_lesson.pdf");
        await pdfService.ExportLessonToPdfAsync(lesson, outputPdf);

        Assert.True(File.Exists(outputPdf));
        byte[] header = await File.ReadAllBytesAsync(outputPdf);
        Assert.True(header.Length > 500);
        // Verify standard "%PDF-" magic header
        Assert.Equal((byte)'%', header[0]);
        Assert.Equal((byte)'P', header[1]);
        Assert.Equal((byte)'D', header[2]);
        Assert.Equal((byte)'F', header[3]);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore Windows SQLite file lock release delay in temp folder
        }
    }
}
