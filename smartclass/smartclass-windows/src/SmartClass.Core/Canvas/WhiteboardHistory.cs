using SmartClass.Core.Models;

namespace SmartClass.Core.Canvas;

public interface IWhiteboardCommand
{
    void Execute();
    void Undo();
}

public sealed class WhiteboardHistory
{
    private readonly Stack<IWhiteboardCommand> _undoStack = new();
    private readonly Stack<IWhiteboardCommand> _redoStack = new();

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;
    public int UndoCount => _undoStack.Count;
    public int RedoCount => _redoStack.Count;

    public event EventHandler? HistoryChanged;

    public void ExecuteCommand(IWhiteboardCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Execute();
        _undoStack.Push(command);
        _redoStack.Clear();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool Undo()
    {
        if (_undoStack.Count == 0)
        {
            return false;
        }

        var cmd = _undoStack.Pop();
        cmd.Undo();
        _redoStack.Push(cmd);
        HistoryChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool Redo()
    {
        if (_redoStack.Count == 0)
        {
            return false;
        }

        var cmd = _redoStack.Pop();
        cmd.Execute();
        _undoStack.Push(cmd);
        HistoryChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class AddStrokeCommand : IWhiteboardCommand
{
    private readonly LessonPage _page;
    private readonly VectorStroke _stroke;

    public AddStrokeCommand(LessonPage page, VectorStroke stroke)
    {
        _page = page;
        _stroke = stroke;
    }

    public void Execute()
    {
        if (!_page.Strokes.Any(s => s.Id == _stroke.Id))
        {
            _page.Strokes.Add(_stroke);
        }
    }

    public void Undo()
    {
        _page.Strokes.RemoveAll(s => s.Id == _stroke.Id);
    }
}

public sealed class AddShapeCommand : IWhiteboardCommand
{
    private readonly LessonPage _page;
    private readonly VectorShape _shape;

    public AddShapeCommand(LessonPage page, VectorShape shape)
    {
        _page = page;
        _shape = shape;
    }

    public void Execute()
    {
        if (!_page.Shapes.Any(s => s.Id == _shape.Id))
        {
            _page.Shapes.Add(_shape);
        }
    }

    public void Undo()
    {
        _page.Shapes.RemoveAll(s => s.Id == _shape.Id);
    }
}

public sealed class AddImageCommand : IWhiteboardCommand
{
    private readonly LessonPage _page;
    private readonly CanvasImageItem _image;

    public AddImageCommand(LessonPage page, CanvasImageItem image)
    {
        _page = page;
        _image = image;
    }

    public void Execute()
    {
        if (!_page.Images.Any(i => i.Id == _image.Id))
        {
            _page.Images.Add(_image);
        }
    }

    public void Undo()
    {
        _page.Images.RemoveAll(i => i.Id == _image.Id);
    }
}

public sealed class EraseItemsCommand : IWhiteboardCommand
{
    private readonly LessonPage _page;
    private readonly List<VectorStroke> _removedStrokes;
    private readonly List<VectorShape> _removedShapes;

    public EraseItemsCommand(LessonPage page, IEnumerable<VectorStroke> strokes, IEnumerable<VectorShape> shapes)
    {
        _page = page;
        _removedStrokes = strokes.ToList();
        _removedShapes = shapes.ToList();
    }

    public bool HasChanges => _removedStrokes.Count > 0 || _removedShapes.Count > 0;

    public void Execute()
    {
        var strokeIds = _removedStrokes.Select(s => s.Id).ToHashSet();
        var shapeIds = _removedShapes.Select(s => s.Id).ToHashSet();
        _page.Strokes.RemoveAll(s => strokeIds.Contains(s.Id));
        _page.Shapes.RemoveAll(s => shapeIds.Contains(s.Id));
    }

    public void Undo()
    {
        foreach (var stroke in _removedStrokes)
        {
            if (!_page.Strokes.Any(s => s.Id == stroke.Id))
            {
                _page.Strokes.Add(stroke);
            }
        }

        foreach (var shape in _removedShapes)
        {
            if (!_page.Shapes.Any(s => s.Id == shape.Id))
            {
                _page.Shapes.Add(shape);
            }
        }
    }
}

public sealed class ClearPageAnnotationsCommand : IWhiteboardCommand
{
    private readonly LessonPage _page;
    private readonly List<VectorStroke> _previousStrokes;
    private readonly List<VectorShape> _previousShapes;

    public ClearPageAnnotationsCommand(LessonPage page)
    {
        _page = page;
        _previousStrokes = page.Strokes.ToList();
        _previousShapes = page.Shapes.ToList();
    }

    public void Execute()
    {
        _page.Strokes.Clear();
        _page.Shapes.Clear();
    }

    public void Undo()
    {
        _page.Strokes.Clear();
        _page.Strokes.AddRange(_previousStrokes);
        _page.Shapes.Clear();
        _page.Shapes.AddRange(_previousShapes);
    }
}

public static class HitTestHelper
{
    /// <summary>
    /// Returns true if the normalized point (px, py) lies within normalizedRadius of any segment in the stroke.
    /// </summary>
    public static bool IsPointNearStroke(VectorStroke stroke, double px, double py, double normalizedRadius)
    {
        if (stroke.Points.Count == 0)
        {
            return false;
        }

        double threshold = normalizedRadius + (stroke.NormalizedThickness * 0.5);
        double thresholdSq = threshold * threshold;

        if (stroke.Points.Count == 1)
        {
            var p = stroke.Points[0];
            return DistanceSquared(px, py, p.X, p.Y) <= thresholdSq;
        }

        for (int i = 0; i < stroke.Points.Count - 1; i++)
        {
            var a = stroke.Points[i];
            var b = stroke.Points[i + 1];
            if (PointToSegmentDistanceSquared(px, py, a.X, a.Y, b.X, b.Y) <= thresholdSq)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsPointNearShape(VectorShape shape, double px, double py, double normalizedRadius)
    {
        double threshold = normalizedRadius + (shape.NormalizedThickness * 0.5);
        double thresholdSq = threshold * threshold;

        switch (shape.ShapeType)
        {
            case ShapeType.Line:
            case ShapeType.Arrow:
                return PointToSegmentDistanceSquared(px, py, shape.StartX, shape.StartY, shape.EndX, shape.EndY) <= thresholdSq;

            case ShapeType.Rectangle:
            {
                double left = Math.Min(shape.StartX, shape.EndX);
                double right = Math.Max(shape.StartX, shape.EndX);
                double top = Math.Min(shape.StartY, shape.EndY);
                double bottom = Math.Max(shape.StartY, shape.EndY);

                return PointToSegmentDistanceSquared(px, py, left, top, right, top) <= thresholdSq
                    || PointToSegmentDistanceSquared(px, py, right, top, right, bottom) <= thresholdSq
                    || PointToSegmentDistanceSquared(px, py, right, bottom, left, bottom) <= thresholdSq
                    || PointToSegmentDistanceSquared(px, py, left, bottom, left, top) <= thresholdSq;
            }

            case ShapeType.Ellipse:
            {
                double cx = (shape.StartX + shape.EndX) * 0.5;
                double cy = (shape.StartY + shape.EndY) * 0.5;
                double rx = Math.Max(0.0001, Math.Abs(shape.EndX - shape.StartX) * 0.5);
                double ry = Math.Max(0.0001, Math.Abs(shape.EndY - shape.StartY) * 0.5);

                double dx = (px - cx) / rx;
                double dy = (py - cy) / ry;
                double distFromOrigin = Math.Sqrt(dx * dx + dy * dy);
                double avgRadius = (rx + ry) * 0.5;
                double normalizedEdgeDist = Math.Abs(distFromOrigin - 1.0) * avgRadius;
                return normalizedEdgeDist <= threshold;
            }

            default:
                return false;
        }
    }

    public static double PointToSegmentDistanceSquared(
        double px, double py,
        double ax, double ay,
        double bx, double by)
    {
        double dx = bx - ax;
        double dy = by - ay;
        double lengthSq = dx * dx + dy * dy;

        if (lengthSq < 1e-12)
        {
            return DistanceSquared(px, py, ax, ay);
        }

        double t = ((px - ax) * dx + (py - ay) * dy) / lengthSq;
        t = Math.Clamp(t, 0.0, 1.0);
        double projX = ax + t * dx;
        double projY = ay + t * dy;
        return DistanceSquared(px, py, projX, projY);
    }

    private static double DistanceSquared(double x1, double y1, double x2, double y2)
    {
        double dx = x1 - x2;
        double dy = y1 - y2;
        return dx * dx + dy * dy;
    }
}
