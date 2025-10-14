using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Algorithms.Interfaces;
using DrawTideApp.Algorithms.Detection;

namespace DrawTideApp.Algorithms.Smoothing;

/// <summary>
/// Implements Bezier curve fitting to convert detected lines into smooth curves
/// </summary>
public class BezierCurveSmoother : ILineSmoother
{
    public async Task<Image<Rgba32>> SmoothLinesAsync(Image<Rgba32> image, LineStructure lineStructure, SmoothingOptions options)
    {
        return await Task.Run(() => SmoothLines(image, lineStructure, options));
    }

    public Image<Rgba32> SmoothLines(Image<Rgba32> image, LineStructure lineStructure, SmoothingOptions options)
    {
        options.Validate();

        var result = image.Clone();

        // Convert detected lines to Bezier curves and redraw them
        var bezierCurves = ConvertLinesToBezierCurves(lineStructure.Lines, options);

        // Clear original lines and draw smooth curves
        ClearOriginalLines(result, lineStructure.Lines, options);
        DrawBezierCurves(result, bezierCurves, options);

        return result;
    }

    private List<BezierCurve> ConvertLinesToBezierCurves(IReadOnlyList<DetectedLine> lines, SmoothingOptions options)
    {
        var curves = new List<BezierCurve>();

        foreach (var line in lines)
        {
            if (line.Length < options.MinLineLength)
                continue;

            var curve = FitBezierCurveToLine(line, options);
            if (curve != null)
            {
                curves.Add(curve);
            }
        }

        return curves;
    }

    private BezierCurve? FitBezierCurveToLine(DetectedLine line, SmoothingOptions options)
    {
        var points = line.Points;
        if (points.Count < 3)
            return null;

        // Sort points to create a proper path
        var sortedPoints = SortPointsAlongLine(points);

        if (sortedPoints.Count < 3)
            return null;

        // For longer lines, break into segments and fit multiple curves
        if (sortedPoints.Count > 20)
        {
            return FitMultiSegmentBezierCurve(sortedPoints, line, options);
        }
        else
        {
            return FitSingleBezierCurve(sortedPoints, line, options);
        }
    }

    private List<(int x, int y)> SortPointsAlongLine(List<(int x, int y)> points)
    {
        if (points.Count < 2)
            return points;

        var sorted = new List<(int x, int y)>();
        var remaining = new List<(int x, int y)>(points);

        // Start with the leftmost point (or topmost if vertical)
        var start = points.OrderBy(p => p.x).ThenBy(p => p.y).First();
        sorted.Add(start);
        remaining.Remove(start);

        // Greedily add the closest remaining point
        while (remaining.Count > 0)
        {
            var current = sorted[^1];
            var next = remaining.OrderBy(p => DistanceSquared(current, p)).First();
            sorted.Add(next);
            remaining.Remove(next);
        }

        return sorted;
    }

    private int DistanceSquared((int x, int y) p1, (int x, int y) p2)
    {
        var dx = p1.x - p2.x;
        var dy = p1.y - p2.y;
        return dx * dx + dy * dy;
    }

    private BezierCurve FitSingleBezierCurve(List<(int x, int y)> points, DetectedLine line, SmoothingOptions options)
    {
        var start = points[0];
        var end = points[^1];

        // Calculate control points based on line characteristics
        var (control1, control2) = CalculateControlPoints(points, line, options);

        return new BezierCurve
        {
            StartPoint = new PointF(start.x, start.y),
            ControlPoint1 = control1,
            ControlPoint2 = control2,
            EndPoint = new PointF(end.x, end.y),
            Thickness = (float)line.Thickness,
            Color = ExtractLineColor(points),
            Segments = new List<BezierSegment> {
                new BezierSegment
                {
                    Start = new PointF(start.x, start.y),
                    Control1 = control1,
                    Control2 = control2,
                    End = new PointF(end.x, end.y)
                }
            }
        };
    }

    private BezierCurve FitMultiSegmentBezierCurve(List<(int x, int y)> points, DetectedLine line, SmoothingOptions options)
    {
        var segments = new List<BezierSegment>();
        var segmentSize = MathF.Max(4, points.Count / 4); // Divide into manageable segments

        for (int i = 0; i < points.Count - 1; i += (int)segmentSize)
        {
            var endIndex = MathF.Min(i + segmentSize + 1, points.Count - 1);
            var segmentPoints = points.Skip(i).Take((int)(endIndex - i + 1)).ToList();

            if (segmentPoints.Count >= 2)
            {
                var segment = CreateBezierSegment(segmentPoints, line, options);
                segments.Add(segment);
            }
        }

        return new BezierCurve
        {
            StartPoint = new PointF(points[0].x, points[0].y),
            EndPoint = new PointF(points[^1].x, points[^1].y),
            Thickness = (float)line.Thickness,
            Color = ExtractLineColor(points),
            Segments = segments
        };
    }

    private BezierSegment CreateBezierSegment(List<(int x, int y)> points, DetectedLine line, SmoothingOptions options)
    {
        var start = points[0];
        var end = points[^1];

        var (control1, control2) = CalculateControlPoints(points, line, options);

        return new BezierSegment
        {
            Start = new PointF(start.x, start.y),
            Control1 = control1,
            Control2 = control2,
            End = new PointF(end.x, end.y)
        };
    }

    private (PointF control1, PointF control2) CalculateControlPoints(List<(int x, int y)> points, DetectedLine line, SmoothingOptions options)
    {
        if (points.Count < 3)
        {
            var start = points[0];
            var end = points[^1];
            var midX = (start.x + end.x) / 2f;
            var midY = (start.y + end.y) / 2f;
            return (new PointF(midX, midY), new PointF(midX, midY));
        }

        var smoothingFactor = options.Intensity * 0.3f;
        var edgePreservation = options.EdgePreservation;

        // Use least squares fitting for control points
        var startPoint = points[0];
        var endPoint = points[^1];
        var length = points.Count;

        // Calculate tangent vectors at start and end
        var startTangent = CalculateTangentAtPoint(points, 0, smoothingFactor);
        var endTangent = CalculateTangentAtPoint(points, length - 1, smoothingFactor);

        // Adjust control point distance based on line characteristics
        var controlDistance = MathF.Min(
            (float)line.Length / 4f * smoothingFactor,
            options.MaxRadius * 2f
        );

        // Apply edge preservation - reduce control distance for straighter lines
        controlDistance *= (1.0f - (float)line.Straightness * edgePreservation);

        var control1 = new PointF(
            startPoint.x + startTangent.x * controlDistance,
            startPoint.y + startTangent.y * controlDistance
        );

        var control2 = new PointF(
            endPoint.x - endTangent.x * controlDistance,
            endPoint.y - endTangent.y * controlDistance
        );

        return (control1, control2);
    }

    private (float x, float y) CalculateTangentAtPoint(List<(int x, int y)> points, int index, float smoothingFactor)
    {
        var windowSize = MathF.Max(1, (int)(points.Count * 0.1f * smoothingFactor));

        var startIndex = MathF.Max(0, index - windowSize);
        var endIndex = MathF.Min(points.Count - 1, index + windowSize);

        if (startIndex >= endIndex)
        {
            // Fallback for edge cases
            if (index > 0)
            {
                var prev = points[index - 1];
                var curr = points[index];
                return (curr.x - prev.x, curr.y - prev.y);
            }
            else if (index < points.Count - 1)
            {
                var curr = points[index];
                var next = points[index + 1];
                return (next.x - curr.x, next.y - curr.y);
            }
            else
            {
                return (1, 0); // Default horizontal tangent
            }
        }

        // Calculate average direction over the window
        var sumX = 0f;
        var sumY = 0f;
        var count = 0;

        for (int i = (int)startIndex; i < endIndex; i++)
        {
            var current = points[i];
            var next = points[i + 1];
            sumX += next.x - current.x;
            sumY += next.y - current.y;
            count++;
        }

        if (count > 0)
        {
            var avgX = sumX / count;
            var avgY = sumY / count;
            var length = MathF.Sqrt(avgX * avgX + avgY * avgY);

            if (length > 0)
            {
                return (avgX / length, avgY / length);
            }
        }

        return (1, 0); // Default tangent
    }

    private Rgba32 ExtractLineColor(List<(int x, int y)> points)
    {
        // For now, return black as the typical hand-drawn line color
        // In a more sophisticated implementation, this could analyze the actual pixel colors
        return Color.Black;
    }

    private void ClearOriginalLines(Image<Rgba32> image, IReadOnlyList<DetectedLine> lines, SmoothingOptions options)
    {
        foreach (var line in lines)
        {
            if (line.Length < options.MinLineLength)
                continue;

            // Clear pixels belonging to the original line
            foreach (var (x, y) in line.Points)
            {
                if (x >= 0 && x < image.Width && y >= 0 && y < image.Height)
                {
                    // Simple approach: set to white (background color)
                    // More sophisticated approach could analyze surrounding pixels
                    image[x, y] = Color.White;
                }
            }
        }
    }

    private void DrawBezierCurves(Image<Rgba32> image, List<BezierCurve> curves, SmoothingOptions options)
    {
        foreach (var curve in curves)
        {
            foreach (var segment in curve.Segments)
            {
                DrawBezierSegment(image, segment, curve.Color, curve.Thickness, options);
            }
        }
    }

    private void DrawBezierSegment(Image<Rgba32> image, BezierSegment segment, Rgba32 color, float thickness, SmoothingOptions options)
    {
        var steps = CalculateStepsForSegment(segment, options);

        for (int i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            var point = EvaluateBezierCurve(segment, t);

            DrawThickPoint(image, point, color, thickness, options);
        }
    }

    private int CalculateStepsForSegment(BezierSegment segment, SmoothingOptions options)
    {
        // Calculate curve length approximation
        var linearLength = PointDistance(segment.Start, segment.End);
        var controlLength1 = PointDistance(segment.Start, segment.Control1);
        var controlLength2 = PointDistance(segment.Control1, segment.Control2);
        var controlLength3 = PointDistance(segment.Control2, segment.End);

        var approximateLength = (linearLength + controlLength1 + controlLength2 + controlLength3) / 2f;

        // More steps for longer curves and higher quality
        return (int)MathF.Max(10, approximateLength * options.Intensity);
    }

    private float PointDistance(PointF p1, PointF p2)
    {
        var dx = p1.X - p2.X;
        var dy = p1.Y - p2.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private PointF EvaluateBezierCurve(BezierSegment segment, float t)
    {
        var oneMinusT = 1f - t;
        var oneMinusTSquared = oneMinusT * oneMinusT;
        var oneMinusTCubed = oneMinusTSquared * oneMinusT;
        var tSquared = t * t;
        var tCubed = tSquared * t;

        var x = oneMinusTCubed * segment.Start.X +
                3f * oneMinusTSquared * t * segment.Control1.X +
                3f * oneMinusT * tSquared * segment.Control2.X +
                tCubed * segment.End.X;

        var y = oneMinusTCubed * segment.Start.Y +
                3f * oneMinusTSquared * t * segment.Control1.Y +
                3f * oneMinusT * tSquared * segment.Control2.Y +
                tCubed * segment.End.Y;

        return new PointF(x, y);
    }

    private void DrawThickPoint(Image<Rgba32> image, PointF point, Rgba32 color, float thickness, SmoothingOptions options)
    {
        var centerX = (int)MathF.Round(point.X);
        var centerY = (int)MathF.Round(point.Y);
        var radius = (int)MathF.Max(1, thickness / 2f);

        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var distance = MathF.Sqrt(dx * dx + dy * dy);
                if (distance <= radius)
                {
                    var x = centerX + dx;
                    var y = centerY + dy;

                    if (x >= 0 && x < image.Width && y >= 0 && y < image.Height)
                    {
                        // Apply anti-aliasing for smoother lines
                        var alpha = 1.0f - (distance / radius);
                        var blendedColor = BlendColors(image[x, y], color, alpha);
                        image[x, y] = blendedColor;
                    }
                }
            }
        }
    }

    private Rgba32 BlendColors(Rgba32 background, Rgba32 foreground, float alpha)
    {
        alpha = MathF.Max(0, MathF.Min(1, alpha));
        var invAlpha = 1f - alpha;

        var r = (byte)(background.R * invAlpha + foreground.R * alpha);
        var g = (byte)(background.G * invAlpha + foreground.G * alpha);
        var b = (byte)(background.B * invAlpha + foreground.B * alpha);
        var a = (byte)MathF.Max(background.A, foreground.A * alpha);

        return new Rgba32(r, g, b, a);
    }
}

/// <summary>
/// Represents a Bezier curve composed of one or more segments
/// </summary>
public class BezierCurve
{
    public PointF StartPoint { get; set; }
    public PointF ControlPoint1 { get; set; }
    public PointF ControlPoint2 { get; set; }
    public PointF EndPoint { get; set; }
    public float Thickness { get; set; }
    public Rgba32 Color { get; set; }
    public List<BezierSegment> Segments { get; set; } = new();
}

/// <summary>
/// Represents a single cubic Bezier curve segment
/// </summary>
public class BezierSegment
{
    public PointF Start { get; set; }
    public PointF Control1 { get; set; }
    public PointF Control2 { get; set; }
    public PointF End { get; set; }
}
