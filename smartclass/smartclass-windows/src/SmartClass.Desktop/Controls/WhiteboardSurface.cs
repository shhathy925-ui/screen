using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SmartClass.Core.Canvas;
using SmartClass.Core.Models;

namespace SmartClass.Desktop.Controls;

/// <summary>
/// High-performance interactive WPF whiteboard and PDF annotation surface.
/// Uses normalized [0..1] coordinates compatible with Android tablet synchronization.
/// Supports Mouse, Touch, and Windows Stylus input with live preview and atomic Undo/Redo commands.
/// </summary>
public sealed class WhiteboardSurface : FrameworkElement
{
    private readonly Dictionary<string, BitmapImage> _imageCache = new(StringComparer.OrdinalIgnoreCase);

    private bool _isDrawing;
    private VectorStroke? _activeStroke;
    private VectorShape? _activeShape;
    private HashSet<string> _erasedStrokeIds = new();
    private HashSet<string> _erasedShapeIds = new();

    public static readonly DependencyProperty CurrentPageProperty =
        DependencyProperty.Register(
            nameof(CurrentPage),
            typeof(LessonPage),
            typeof(WhiteboardSurface),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty HistoryProperty =
        DependencyProperty.Register(
            nameof(History),
            typeof(WhiteboardHistory),
            typeof(WhiteboardSurface),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ActiveToolProperty =
        DependencyProperty.Register(
            nameof(ActiveTool),
            typeof(DrawingToolType),
            typeof(WhiteboardSurface),
            new PropertyMetadata(DrawingToolType.Pen));

    public static readonly DependencyProperty ActiveColorHexProperty =
        DependencyProperty.Register(
            nameof(ActiveColorHex),
            typeof(string),
            typeof(WhiteboardSurface),
            new PropertyMetadata("#38BDF8"));

    public static readonly DependencyProperty StrokeThicknessPxProperty =
        DependencyProperty.Register(
            nameof(StrokeThicknessPx),
            typeof(double),
            typeof(WhiteboardSurface),
            new PropertyMetadata(4.0));

    public static readonly DependencyProperty RedrawVersionProperty =
        DependencyProperty.Register(
            nameof(RedrawVersion),
            typeof(int),
            typeof(WhiteboardSurface),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public LessonPage? CurrentPage
    {
        get => (LessonPage?)GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    public WhiteboardHistory? History
    {
        get => (WhiteboardHistory?)GetValue(HistoryProperty);
        set => SetValue(HistoryProperty, value);
    }

    public DrawingToolType ActiveTool
    {
        get => (DrawingToolType)GetValue(ActiveToolProperty);
        set => SetValue(ActiveToolProperty, value);
    }

    public string ActiveColorHex
    {
        get => (string)GetValue(ActiveColorHexProperty);
        set => SetValue(ActiveColorHexProperty, value);
    }

    public double StrokeThicknessPx
    {
        get => (double)GetValue(StrokeThicknessPxProperty);
        set => SetValue(StrokeThicknessPxProperty, value);
    }

    public int RedrawVersion
    {
        get => (int)GetValue(RedrawVersionProperty);
        set => SetValue(RedrawVersionProperty, value);
    }

    public event EventHandler? ContentModified;

    public WhiteboardSurface()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = Cursors.Cross;
        FlowDirection = FlowDirection.LeftToRight; // Canvas coordinates remain geometric regardless of UI RTL

        // Eliminate Windows touch/stylus press-and-hold delay on interactive smartboards
        Stylus.SetIsPressAndHoldEnabled(this, false);
        Stylus.SetIsFlicksEnabled(this, false);
        Stylus.SetIsTapFeedbackEnabled(this, false);
    }

    private Rect ComputePageRect()
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 1 || h <= 1)
        {
            return Rect.Empty;
        }

        double aspect = CurrentPage is { AspectRatio: > 0.1 } page ? page.AspectRatio : (16.0 / 9.0);
        double containerAspect = w / h;

        if (containerAspect > aspect)
        {
            double drawW = h * aspect;
            return new Rect((w - drawW) / 2.0, 0, drawW, h);
        }
        else
        {
            double drawH = w / aspect;
            return new Rect(0, (h - drawH) / 2.0, w, drawH);
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var pageRect = ComputePageRect();
        if (CurrentPage is null || pageRect.IsEmpty || pageRect.Width <= 1 || pageRect.Height <= 1)
        {
            return;
        }

        var pos = e.GetPosition(this);
        if (!pageRect.Contains(pos))
        {
            return;
        }

        CaptureMouse();
        double nx = Math.Clamp((pos.X - pageRect.X) / pageRect.Width, 0.0, 1.0);
        double ny = Math.Clamp((pos.Y - pageRect.Y) / pageRect.Height, 0.0, 1.0);
        double pressure = GetStylusPressure(e);

        BeginPointerInteraction(nx, ny, pressure);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var pageRect = ComputePageRect();
        if (!_isDrawing || CurrentPage is null || pageRect.IsEmpty || pageRect.Width <= 1 || pageRect.Height <= 1)
        {
            return;
        }

        var pos = e.GetPosition(this);
        double nx = Math.Clamp((pos.X - pageRect.X) / pageRect.Width, 0.0, 1.0);
        double ny = Math.Clamp((pos.Y - pageRect.Y) / pageRect.Height, 0.0, 1.0);
        double pressure = GetStylusPressure(e);

        UpdatePointerInteraction(nx, ny, pressure);
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!_isDrawing)
        {
            return;
        }

        ReleaseMouseCapture();
        EndPointerInteraction();
        e.Handled = true;
    }

    private void BeginPointerInteraction(double nx, double ny, double pressure)
    {
        _isDrawing = true;
        double normalizedThickness = Math.Clamp(StrokeThicknessPx / 1000.0, 0.001, 0.06);

        switch (ActiveTool)
        {
            case DrawingToolType.Pen:
            case DrawingToolType.Highlighter:
                bool isHighlighter = ActiveTool == DrawingToolType.Highlighter;
                _activeStroke = new VectorStroke
                {
                    ColorHex = ActiveColorHex,
                    NormalizedThickness = isHighlighter ? normalizedThickness * 3.2 : normalizedThickness,
                    IsHighlighter = isHighlighter,
                    Opacity = isHighlighter ? 0.36 : 1.0
                };
                _activeStroke.Points.Add(new StrokePoint(nx, ny, pressure));
                InvalidateVisual();
                break;

            case DrawingToolType.Line:
            case DrawingToolType.Rectangle:
            case DrawingToolType.Ellipse:
            case DrawingToolType.Arrow:
                _activeShape = new VectorShape
                {
                    ShapeType = MapShapeType(ActiveTool),
                    ColorHex = ActiveColorHex,
                    NormalizedThickness = normalizedThickness,
                    StartX = nx,
                    StartY = ny,
                    EndX = nx,
                    EndY = ny
                };
                InvalidateVisual();
                break;

            case DrawingToolType.Eraser:
                _erasedStrokeIds = new HashSet<string>();
                _erasedShapeIds = new HashSet<string>();
                CollectEraserHits(nx, ny);
                InvalidateVisual();
                break;
        }
    }

    private void UpdatePointerInteraction(double nx, double ny, double pressure)
    {
        if (_activeStroke is not null)
        {
            var last = _activeStroke.Points[^1];
            double dx = nx - last.X;
            double dy = ny - last.Y;
            if ((dx * dx) + (dy * dy) >= 0.000002)
            {
                _activeStroke.Points.Add(new StrokePoint(nx, ny, pressure));
                InvalidateVisual();
            }
        }
        else if (_activeShape is not null)
        {
            _activeShape.EndX = nx;
            _activeShape.EndY = ny;
            InvalidateVisual();
        }
        else if (ActiveTool == DrawingToolType.Eraser)
        {
            if (CollectEraserHits(nx, ny))
            {
                InvalidateVisual();
            }
        }
    }

    private void EndPointerInteraction()
    {
        _isDrawing = false;
        var page = CurrentPage;
        var history = History;

        if (page is null)
        {
            _activeStroke = null;
            _activeShape = null;
            return;
        }

        if (_activeStroke is not null)
        {
            var stroke = _activeStroke;
            _activeStroke = null;
            if (history is not null)
            {
                history.ExecuteCommand(new AddStrokeCommand(page, stroke));
            }
            else
            {
                page.Strokes.Add(stroke);
            }
            ContentModified?.Invoke(this, EventArgs.Empty);
        }
        else if (_activeShape is not null)
        {
            var shape = _activeShape;
            _activeShape = null;
            double dist = Math.Abs(shape.EndX - shape.StartX) + Math.Abs(shape.EndY - shape.StartY);
            if (dist > 0.003)
            {
                if (history is not null)
                {
                    history.ExecuteCommand(new AddShapeCommand(page, shape));
                }
                else
                {
                    page.Shapes.Add(shape);
                }
                ContentModified?.Invoke(this, EventArgs.Empty);
            }
        }
        else if (ActiveTool == DrawingToolType.Eraser && (_erasedStrokeIds.Count > 0 || _erasedShapeIds.Count > 0))
        {
            var strokesToRemove = page.Strokes.Where(s => _erasedStrokeIds.Contains(s.Id)).ToList();
            var shapesToRemove = page.Shapes.Where(s => _erasedShapeIds.Contains(s.Id)).ToList();
            _erasedStrokeIds.Clear();
            _erasedShapeIds.Clear();

            var eraseCmd = new EraseItemsCommand(page, strokesToRemove, shapesToRemove);
            if (eraseCmd.HasChanges)
            {
                if (history is not null)
                {
                    history.ExecuteCommand(eraseCmd);
                }
                else
                {
                    eraseCmd.Execute();
                }
                ContentModified?.Invoke(this, EventArgs.Empty);
            }
        }

        InvalidateVisual();
    }

    private bool CollectEraserHits(double nx, double ny)
    {
        if (CurrentPage is null)
        {
            return false;
        }

        bool foundAny = false;
        double eraserRadius = Math.Clamp((StrokeThicknessPx * 2.5) / 1000.0, 0.012, 0.06);

        foreach (var stroke in CurrentPage.Strokes)
        {
            if (!_erasedStrokeIds.Contains(stroke.Id) &&
                HitTestHelper.IsPointNearStroke(stroke, nx, ny, eraserRadius))
            {
                _erasedStrokeIds.Add(stroke.Id);
                foundAny = true;
            }
        }

        foreach (var shape in CurrentPage.Shapes)
        {
            if (!_erasedShapeIds.Contains(shape.Id) &&
                HitTestHelper.IsPointNearShape(shape, nx, ny, eraserRadius))
            {
                _erasedShapeIds.Add(shape.Id);
                foundAny = true;
            }
        }

        return foundAny;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        double outerWidth = ActualWidth;
        double outerHeight = ActualHeight;
        if (outerWidth <= 0 || outerHeight <= 0)
        {
            return;
        }

        // Subtle outer mat when window aspect differs from page aspect
        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(7, 17, 31)), null, new Rect(0, 0, outerWidth, outerHeight));

        var pageRect = ComputePageRect();
        if (pageRect.IsEmpty || pageRect.Width <= 1 || pageRect.Height <= 1)
        {
            return;
        }

        var page = CurrentPage;
        Color bgColor = ParseColor(page?.BackgroundColorHex ?? "#0F1E36", 255);
        dc.DrawRectangle(new SolidColorBrush(bgColor), null, pageRect);

        if (page is null)
        {
            return;
        }

        dc.PushClip(new RectangleGeometry(pageRect));
        dc.PushTransform(new TranslateTransform(pageRect.X, pageRect.Y));

        double width = pageRect.Width;
        double height = pageRect.Height;

        // 1. Background PDF page image filling the matched-aspect page rect 1:1
        if (!string.IsNullOrWhiteSpace(page.BackgroundImagePath))
        {
            var bgBitmap = LoadCachedBitmap(page.BackgroundImagePath);
            if (bgBitmap is not null)
            {
                dc.DrawImage(bgBitmap, new Rect(0, 0, width, height));
            }
        }

        // 2. Inserted classroom images
        foreach (var imageItem in page.Images)
        {
            var bmp = LoadCachedBitmap(imageItem.LocalFilePath);
            if (bmp is not null)
            {
                var rect = new Rect(
                    imageItem.X * width,
                    imageItem.Y * height,
                    imageItem.Width * width,
                    imageItem.Height * height);
                dc.DrawImage(bmp, rect);
            }
        }

        // 3. Committed vector strokes
        foreach (var stroke in page.Strokes)
        {
            if (_isDrawing && ActiveTool == DrawingToolType.Eraser && _erasedStrokeIds.Contains(stroke.Id))
            {
                continue;
            }
            DrawStroke(dc, stroke, width, height);
        }

        // 4. Committed vector shapes
        foreach (var shape in page.Shapes)
        {
            if (_isDrawing && ActiveTool == DrawingToolType.Eraser && _erasedShapeIds.Contains(shape.Id))
            {
                continue;
            }
            DrawShape(dc, shape, width, height);
        }

        // 5. Live in-progress stroke or shape preview
        if (_activeStroke is not null)
        {
            DrawStroke(dc, _activeStroke, width, height);
        }

        if (_activeShape is not null)
        {
            DrawShape(dc, _activeShape, width, height);
        }

        dc.Pop(); // TranslateTransform
        dc.Pop(); // Clip
    }

    private static void DrawStroke(DrawingContext dc, VectorStroke stroke, double width, double height)
    {
        if (stroke.Points.Count == 0)
        {
            return;
        }

        byte alpha = (byte)Math.Clamp((int)Math.Round(stroke.Opacity * 255), 15, 255);
        var color = ParseColor(stroke.ColorHex, alpha);
        var brush = new SolidColorBrush(color);
        brush.Freeze();

        double thickness = Math.Max(1.2, stroke.NormalizedThickness * width);
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();

        if (stroke.Points.Count == 1)
        {
            var p = stroke.Points[0];
            dc.DrawEllipse(brush, null, new Point(p.X * width, p.Y * height), thickness / 2.0, thickness / 2.0);
            return;
        }

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            var first = stroke.Points[0];
            ctx.BeginFigure(new Point(first.X * width, first.Y * height), isFilled: false, isClosed: false);
            for (int i = 1; i < stroke.Points.Count; i++)
            {
                var pt = stroke.Points[i];
                ctx.LineTo(new Point(pt.X * width, pt.Y * height), isStroked: true, isSmoothJoin: true);
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private static void DrawShape(DrawingContext dc, VectorShape shape, double width, double height)
    {
        var color = ParseColor(shape.ColorHex, 255);
        var brush = new SolidColorBrush(color);
        brush.Freeze();

        double thickness = Math.Max(1.5, shape.NormalizedThickness * width);
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();

        var p1 = new Point(shape.StartX * width, shape.StartY * height);
        var p2 = new Point(shape.EndX * width, shape.EndY * height);

        switch (shape.ShapeType)
        {
            case ShapeType.Line:
                dc.DrawLine(pen, p1, p2);
                break;

            case ShapeType.Rectangle:
                dc.DrawRectangle(null, pen, new Rect(p1, p2));
                break;

            case ShapeType.Ellipse:
            {
                var rect = new Rect(p1, p2);
                var center = new Point(rect.X + (rect.Width / 2.0), rect.Y + (rect.Height / 2.0));
                dc.DrawEllipse(null, pen, center, rect.Width / 2.0, rect.Height / 2.0);
                break;
            }

            case ShapeType.Arrow:
            {
                dc.DrawLine(pen, p1, p2);
                double headLen = Math.Max(12.0, thickness * 4.0);
                double angle = Math.Atan2(p2.Y - p1.Y, p2.X - p1.X);
                const double spread = Math.PI / 6.0;
                var wingA = new Point(p2.X - headLen * Math.Cos(angle - spread), p2.Y - headLen * Math.Sin(angle - spread));
                var wingB = new Point(p2.X - headLen * Math.Cos(angle + spread), p2.Y - headLen * Math.Sin(angle + spread));
                dc.DrawLine(pen, p2, wingA);
                dc.DrawLine(pen, p2, wingB);
                break;
            }
        }
    }

    private BitmapImage? LoadCachedBitmap(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        if (_imageCache.TryGetValue(path, out var cached))
        {
            return cached;
        }

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            _imageCache[path] = bmp;
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static double GetStylusPressure(MouseEventArgs e)
    {
        if (e.StylusDevice is not null)
        {
            var pts = e.StylusDevice.GetStylusPoints(null);
            if (pts.Count > 0)
            {
                return Math.Clamp(pts[^1].PressureFactor, 0.1, 1.0);
            }
        }
        return 0.5;
    }

    private static ShapeType MapShapeType(DrawingToolType tool) => tool switch
    {
        DrawingToolType.Line => ShapeType.Line,
        DrawingToolType.Rectangle => ShapeType.Rectangle,
        DrawingToolType.Ellipse => ShapeType.Ellipse,
        DrawingToolType.Arrow => ShapeType.Arrow,
        _ => ShapeType.Line
    };

    private static Color ParseColor(string hex, byte alpha)
    {
        try
        {
            var parsed = (Color)ColorConverter.ConvertFromString(hex);
            return Color.FromArgb(alpha, parsed.R, parsed.G, parsed.B);
        }
        catch
        {
            return Color.FromArgb(alpha, 56, 189, 248);
        }
    }
}
