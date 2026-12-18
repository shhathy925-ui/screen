namespace SmartClass.Core.Models;

public enum DrawingToolType
{
    Pen = 0,
    Highlighter = 1,
    Eraser = 2,
    Line = 3,
    Rectangle = 4,
    Ellipse = 5,
    Arrow = 6
}

public enum ShapeType
{
    Line = 0,
    Rectangle = 1,
    Ellipse = 2,
    Arrow = 3
}

/// <summary>
/// Normalized point on a page where X and Y are in [0.0, 1.0].
/// Pressure is in [0.0, 1.0] (default 0.5 for mouse input).
/// </summary>
public sealed record StrokePoint(double X, double Y, double Pressure = 0.5);

public sealed class VectorStroke
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ColorHex { get; set; } = "#38BDF8";
    /// <summary>
    /// Normalized thickness relative to a 1000px reference canvas width.
    /// </summary>
    public double NormalizedThickness { get; set; } = 0.004;
    public bool IsHighlighter { get; set; }
    public double Opacity { get; set; } = 1.0;
    public List<StrokePoint> Points { get; set; } = new();
    public long CreatedUtcMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

public sealed class VectorShape
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public ShapeType ShapeType { get; set; }
    public string ColorHex { get; set; } = "#38BDF8";
    public double NormalizedThickness { get; set; } = 0.004;
    public double StartX { get; set; }
    public double StartY { get; set; }
    public double EndX { get; set; }
    public double EndY { get; set; }
    public long CreatedUtcMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

public sealed class CanvasImageItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string LocalFilePath { get; set; } = string.Empty;
    public double X { get; set; } = 0.1;
    public double Y { get; set; } = 0.1;
    public double Width { get; set; } = 0.4;
    public double Height { get; set; } = 0.4;
}

public sealed class LessonPage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int PageIndex { get; set; }
    /// <summary>
    /// Width / Height aspect ratio of this page (default 16:9 for blank board, exact page ratio for PDF pages).
    /// Ensures pixel-accurate annotation alignment across window resizes, PDF export, and Android sync.
    /// </summary>
    public double AspectRatio { get; set; } = 16.0 / 9.0;
    /// <summary>
    /// Optional local rendered PNG path (for imported PDF pages) or null for blank whiteboard pages.
    /// </summary>
    public string? BackgroundImagePath { get; set; }
    public string? SourcePdfPath { get; set; }
    public int? SourcePdfPageNumber { get; set; }
    public string BackgroundColorHex { get; set; } = "#0F1E36";
    public List<VectorStroke> Strokes { get; set; } = new();
    public List<VectorShape> Shapes { get; set; } = new();
    public List<CanvasImageItem> Images { get; set; } = new();
}

public sealed class Lesson
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<LessonPage> Pages { get; set; } = new();

    public static Lesson CreateBlank(string title, string backgroundHex = "#0F1E36")
    {
        var lesson = new Lesson
        {
            Title = title,
            CreatedUtc = DateTimeOffset.UtcNow,
            UpdatedUtc = DateTimeOffset.UtcNow
        };
        lesson.Pages.Add(new LessonPage
        {
            PageIndex = 0,
            BackgroundColorHex = backgroundHex
        });
        return lesson;
    }
}

public sealed class LessonSummary
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public int PageCount { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
