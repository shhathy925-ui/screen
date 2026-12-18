using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PDFtoImage;
using SmartClass.Core.Models;

namespace SmartClass.Pdf.Services;

public interface IPdfDocumentService
{
    /// <summary>
    /// Renders all pages of a local PDF file to PNG images inside outputDirectory using offline PDFium.
    /// Returns LessonPage objects ready for annotation.
    /// </summary>
    Task<IReadOnlyList<LessonPage>> ImportPdfPagesAsync(
        string pdfFilePath,
        string outputDirectory,
        int renderDpi = 150,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports a Lesson (including background PDF pages, inserted images, strokes, highlighters, and shapes)
    /// to a flattened local PDF file.
    /// </summary>
    Task ExportLessonToPdfAsync(
        Lesson lesson,
        string destinationPdfPath,
        CancellationToken cancellationToken = default);
}

public sealed class PdfDocumentService : IPdfDocumentService
{
    private const double DefaultPageWidthPt = 842.0;  // A4 Landscape width in points
    private const double DefaultPageHeightPt = 595.0; // A4 Landscape height in points

    public async Task<IReadOnlyList<LessonPage>> ImportPdfPagesAsync(
        string pdfFilePath,
        string outputDirectory,
        int renderDpi = 150,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(pdfFilePath))
        {
            throw new FileNotFoundException("PDF file does not exist.", pdfFilePath);
        }

        Directory.CreateDirectory(outputDirectory);
        byte[] pdfBytes = await File.ReadAllBytesAsync(pdfFilePath, cancellationToken);

        return await Task.Run(() =>
        {
            var importedPages = new List<LessonPage>();
            using var pdfStream = new MemoryStream(pdfBytes, writable: false);
            int pageCount = Conversion.GetPageCount(pdfStream, leaveOpen: true);
            var options = new RenderOptions(Dpi: renderDpi);

            for (int pageIndex = 0; pageIndex < pageCount; pageIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string renderedPngPath = Path.Combine(outputDirectory, $"pdf_{Guid.NewGuid():N}_p{pageIndex + 1}.png");
                pdfStream.Position = 0;
                Conversion.SavePng(renderedPngPath, pdfStream, page: pageIndex, leaveOpen: true, options: options);
                double aspectRatio = TryReadPngAspectRatio(renderedPngPath) ?? (DefaultPageWidthPt / DefaultPageHeightPt);

                importedPages.Add(new LessonPage
                {
                    PageIndex = pageIndex,
                    AspectRatio = aspectRatio,
                    BackgroundImagePath = renderedPngPath,
                    SourcePdfPath = pdfFilePath,
                    SourcePdfPageNumber = pageIndex + 1,
                    BackgroundColorHex = "#FFFFFF"
                });
            }

            return (IReadOnlyList<LessonPage>)importedPages;
        }, cancellationToken);
    }

    public async Task ExportLessonToPdfAsync(
        Lesson lesson,
        string destinationPdfPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lesson);

        string? directory = Path.GetDirectoryName(destinationPdfPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await Task.Run(() =>
        {
            using var document = new PdfDocument();
            document.Info.Title = string.IsNullOrWhiteSpace(lesson.Title) ? "SMARTCLASS Lesson" : lesson.Title;
            document.Info.Author = "SMARTCLASS Offline Teaching System";
            document.Info.Subject = lesson.Subject;

            foreach (var lessonPage in lesson.Pages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                double aspect = lessonPage.AspectRatio > 0.1 ? lessonPage.AspectRatio : (16.0 / 9.0);
                double pageW = DefaultPageWidthPt;
                double pageH = Math.Clamp(pageW / aspect, 200.0, 2000.0);

                var pdfPage = document.AddPage();
                pdfPage.Width = XUnit.FromPoint(pageW);
                pdfPage.Height = XUnit.FromPoint(pageH);

                using var gfx = XGraphics.FromPdfPage(pdfPage);
                double width = pdfPage.Width.Point;
                double height = pdfPage.Height.Point;

                // 1. Fill page background color
                var bgBrush = new XSolidBrush(ParseHexColor(lessonPage.BackgroundColorHex, 255));
                gfx.DrawRectangle(bgBrush, 0, 0, width, height);

                // 2. Render background PDF page image filling the matched-aspect page 1:1
                if (!string.IsNullOrWhiteSpace(lessonPage.BackgroundImagePath) && File.Exists(lessonPage.BackgroundImagePath))
                {
                    using var bgImg = XImage.FromFile(lessonPage.BackgroundImagePath);
                    gfx.DrawImage(bgImg, 0, 0, width, height);
                }

                // 3. Render inserted images
                foreach (var imgItem in lessonPage.Images)
                {
                    if (!string.IsNullOrWhiteSpace(imgItem.LocalFilePath) && File.Exists(imgItem.LocalFilePath))
                    {
                        using var xImg = XImage.FromFile(imgItem.LocalFilePath);
                        gfx.DrawImage(
                            xImg,
                            imgItem.X * width,
                            imgItem.Y * height,
                            imgItem.Width * width,
                            imgItem.Height * height);
                    }
                }

                // 4. Render vector strokes (pen & highlighter)
                foreach (var stroke in lessonPage.Strokes)
                {
                    if (stroke.Points.Count == 0)
                    {
                        continue;
                    }

                    byte alpha = (byte)Math.Clamp((int)Math.Round(stroke.Opacity * 255), 10, 255);
                    if (stroke.IsHighlighter && alpha > 120)
                    {
                        alpha = 100;
                    }

                    var color = ParseHexColor(stroke.ColorHex, alpha);
                    double penWidth = Math.Max(0.8, stroke.NormalizedThickness * width);
                    var pen = new XPen(color, penWidth)
                    {
                        LineCap = XLineCap.Round,
                        LineJoin = XLineJoin.Round
                    };

                    if (stroke.Points.Count == 1)
                    {
                        var p = stroke.Points[0];
                        gfx.DrawEllipse(
                            new XSolidBrush(color),
                            (p.X * width) - (penWidth / 2),
                            (p.Y * height) - (penWidth / 2),
                            penWidth,
                            penWidth);
                    }
                    else
                    {
                        var xPoints = stroke.Points
                            .Select(p => new XPoint(p.X * width, p.Y * height))
                            .ToArray();
                        gfx.DrawLines(pen, xPoints);
                    }
                }

                // 5. Render vector shapes
                foreach (var shape in lessonPage.Shapes)
                {
                    var color = ParseHexColor(shape.ColorHex, 255);
                    double penWidth = Math.Max(1.0, shape.NormalizedThickness * width);
                    var pen = new XPen(color, penWidth)
                    {
                        LineCap = XLineCap.Round,
                        LineJoin = XLineJoin.Round
                    };

                    double x1 = shape.StartX * width;
                    double y1 = shape.StartY * height;
                    double x2 = shape.EndX * width;
                    double y2 = shape.EndY * height;

                    switch (shape.ShapeType)
                    {
                        case ShapeType.Line:
                            gfx.DrawLine(pen, x1, y1, x2, y2);
                            break;

                        case ShapeType.Rectangle:
                            gfx.DrawRectangle(
                                pen,
                                Math.Min(x1, x2),
                                Math.Min(y1, y2),
                                Math.Abs(x2 - x1),
                                Math.Abs(y2 - y1));
                            break;

                        case ShapeType.Ellipse:
                            gfx.DrawEllipse(
                                pen,
                                Math.Min(x1, x2),
                                Math.Min(y1, y2),
                                Math.Abs(x2 - x1),
                                Math.Abs(y2 - y1));
                            break;

                        case ShapeType.Arrow:
                            gfx.DrawLine(pen, x1, y1, x2, y2);
                            DrawArrowHead(gfx, pen, x1, y1, x2, y2, Math.Max(8.0, penWidth * 3.5));
                            break;
                    }
                }
            }

            document.Save(destinationPdfPath);
        }, cancellationToken);
    }

    /// <summary>
    /// Reads width and height directly from a PNG file's 24-byte IHDR header (big-endian) without external libraries.
    /// </summary>
    public static double? TryReadPngAspectRatio(string pngFilePath)
    {
        try
        {
            using var fs = File.OpenRead(pngFilePath);
            Span<byte> header = stackalloc byte[24];
            if (fs.Read(header) < 24)
            {
                return null;
            }

            // PNG signature: 89 50 4E 47 0D 0A 1A 0A
            if (header[0] != 0x89 || header[1] != 0x50 || header[2] != 0x4E || header[3] != 0x47)
            {
                return null;
            }

            uint width = ((uint)header[16] << 24) | ((uint)header[17] << 16) | ((uint)header[18] << 8) | header[19];
            uint height = ((uint)header[20] << 24) | ((uint)header[21] << 16) | ((uint)header[22] << 8) | header[23];
            if (width == 0 || height == 0)
            {
                return null;
            }

            return (double)width / height;
        }
        catch
        {
            return null;
        }
    }

    private static void DrawArrowHead(XGraphics gfx, XPen pen, double x1, double y1, double x2, double y2, double headLength)
    {
        double angle = Math.Atan2(y2 - y1, x2 - x1);
        const double spread = Math.PI / 6.0;

        double ax = x2 - headLength * Math.Cos(angle - spread);
        double ay = y2 - headLength * Math.Sin(angle - spread);
        double bx = x2 - headLength * Math.Cos(angle + spread);
        double by = y2 - headLength * Math.Sin(angle + spread);

        gfx.DrawLine(pen, x2, y2, ax, ay);
        gfx.DrawLine(pen, x2, y2, bx, by);
    }

    private static XColor ParseHexColor(string? hex, byte alpha)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return XColor.FromArgb(alpha, 56, 189, 248);
        }

        string cleaned = hex.Trim().TrimStart('#');
        if (cleaned.Length == 6 &&
            byte.TryParse(cleaned[0..2], System.Globalization.NumberStyles.HexNumber, null, out byte r) &&
            byte.TryParse(cleaned[2..4], System.Globalization.NumberStyles.HexNumber, null, out byte g) &&
            byte.TryParse(cleaned[4..6], System.Globalization.NumberStyles.HexNumber, null, out byte b))
        {
            return XColor.FromArgb(alpha, r, g, b);
        }

        if (cleaned.Length == 8 &&
            byte.TryParse(cleaned[2..4], System.Globalization.NumberStyles.HexNumber, null, out byte r8) &&
            byte.TryParse(cleaned[4..6], System.Globalization.NumberStyles.HexNumber, null, out byte g8) &&
            byte.TryParse(cleaned[6..8], System.Globalization.NumberStyles.HexNumber, null, out byte b8))
        {
            return XColor.FromArgb(alpha, r8, g8, b8);
        }

        return XColor.FromArgb(alpha, 56, 189, 248);
    }
}
