using SixLabors.ImageSharp;

namespace DrawTideApp.Algorithms.Detection;

/// <summary>
/// Analyzes line structures in edge maps
/// </summary>
public class LineStructureAnalyzer
{
    public async Task<LineStructure> AnalyzeStructureAsync(EdgeMap edgeMap, LineAnalysisOptions options)
    {
        return await Task.Run(() => AnalyzeStructure(edgeMap, options));
    }

    public LineStructure AnalyzeStructure(EdgeMap edgeMap, LineAnalysisOptions options)
    {
        var components = FindConnectedComponents(edgeMap);
        var lines = new List<DetectedLine>();

        foreach (var component in components)
        {
            if (component.Count < options.MinLineLength)
                continue;

            var line = AnalyzeComponent(component, options);
            if (line != null && line.Straightness >= options.MinStraightness)
                lines.Add(line);
        }

        return new LineStructure(lines, edgeMap.Width, edgeMap.Height);
    }

    private List<List<(int x, int y)>> FindConnectedComponents(EdgeMap edgeMap)
    {
        var visited = new bool[edgeMap.Width, edgeMap.Height];
        var components = new List<List<(int x, int y)>>();

        for (int y = 0; y < edgeMap.Height; y++)
        {
            for (int x = 0; x < edgeMap.Width; x++)
            {
                if (edgeMap.IsEdge(x, y) && !visited[x, y])
                {
                    var component = new List<(int x, int y)>();
                    FloodFill(edgeMap, x, y, visited, component);
                    if (component.Count > 0)
                        components.Add(component);
                }
            }
        }

        return components;
    }

    private void FloodFill(EdgeMap edgeMap, int startX, int startY, bool[,] visited, List<(int x, int y)> component)
    {
        var stack = new Stack<(int x, int y)>();
        stack.Push((startX, startY));

        while (stack.Count > 0)
        {
            var (x, y) = stack.Pop();

            if (x < 0 || x >= edgeMap.Width || y < 0 || y >= edgeMap.Height ||
                visited[x, y] || !edgeMap.IsEdge(x, y))
                continue;

            visited[x, y] = true;
            component.Add((x, y));

            // Check 8-connected neighbors
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    stack.Push((x + dx, y + dy));
                }
            }
        }
    }

    private DetectedLine? AnalyzeComponent(List<(int x, int y)> component, LineAnalysisOptions options)
    {
        if (component.Count < 2)
            return null;

        // Calculate basic properties
        var minX = component.Min(p => p.x);
        var maxX = component.Max(p => p.x);
        var minY = component.Min(p => p.y);
        var maxY = component.Max(p => p.y);

        var width = maxX - minX + 1;
        var height = maxY - minY + 1;
        var length = Math.Sqrt(width * width + height * height);

        if (length < options.MinLineLength)
            return null;

        // Calculate thickness estimation
        var thickness = EstimateThickness(component, width, height);

        if (thickness > options.MaxThickness)
            return null;

        // Calculate straightness (how close to a straight line)
        var straightness = CalculateStraightness(component);

        return new DetectedLine
        {
            Points = component,
            BoundingBox = new Rectangle(minX, minY, width, height),
            Length = length,
            Thickness = thickness,
            Straightness = straightness,
            IsHorizontal = width > height * 1.5,
            IsVertical = height > width * 1.5
        };
    }

    private double EstimateThickness(List<(int x, int y)> points, int width, int height)
    {
        if (points.Count < 3)
            return 1.0;

        // Use density-based thickness estimation
        var area = width * height;
        var pointCount = points.Count;
        var maxDimension = Math.Max(width, height);

        // Estimate thickness as the ratio of points to the major dimension
        return Math.Min(pointCount / Math.Max(1.0, maxDimension), maxDimension);
    }

    private double CalculateStraightness(List<(int x, int y)> points)
    {
        if (points.Count < 3)
            return 1.0; // Perfect straightness for very short lines

        // Fit a line using least squares
        var n = points.Count;
        var sumX = points.Sum(p => (double)p.x);
        var sumY = points.Sum(p => (double)p.y);
        var sumXY = points.Sum(p => (double)p.x * p.y);
        var sumXX = points.Sum(p => (double)p.x * p.x);
        var sumYY = points.Sum(p => (double)p.y * p.y);

        // Handle vertical lines
        if (Math.Abs(n * sumXX - sumX * sumX) < 1e-6)
        {
            // Calculate deviation from vertical line
            var avgX = sumX / n;
            var verticalDeviation = points.Sum(p => Math.Abs(p.x - avgX));
            var avgVerticalDeviation = verticalDeviation / n;
            var maxSpread = Math.Max(1.0, points.Max(p => Math.Abs(p.x - avgX)));
            return Math.Max(0.0, 1.0 - (avgVerticalDeviation / maxSpread));
        }

        var slope = (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
        var intercept = (sumY - slope * sumX) / n;

        // Calculate average deviation from the fitted line
        var lineDeviation = points.Sum(p =>
        {
            var expectedY = slope * p.x + intercept;
            return Math.Abs(p.y - expectedY);
        });

        var avgLineDeviation = lineDeviation / n;
        var maxDeviation = Math.Max(1.0, Math.Sqrt((sumYY - 2 * intercept * sumY + n * intercept * intercept) / n));

        // Return straightness as 1.0 - (normalized deviation)
        return Math.Max(0.0, 1.0 - (avgLineDeviation / maxDeviation));
    }
}

/// <summary>
/// Options for line analysis
/// </summary>
public class LineAnalysisOptions
{
    public int MinLineLength { get; set; } = 10;
    public double MinStraightness { get; set; } = 0.3;
    public double MaxThickness { get; set; } = 50.0;
}

/// <summary>
/// Represents a detected line in an image
/// </summary>
public class DetectedLine
{
    public List<(int x, int y)> Points { get; set; } = new();
    public Rectangle BoundingBox { get; set; }
    public double Length { get; set; }
    public double Thickness { get; set; }
    public double Straightness { get; set; }
    public bool IsHorizontal { get; set; }
    public bool IsVertical { get; set; }
    public bool IsDiagonal => !IsHorizontal && !IsVertical;
}

/// <summary>
/// Contains analysis results for all detected lines
/// </summary>
public class LineStructure
{
    public IReadOnlyList<DetectedLine> Lines { get; }
    public int Width { get; }
    public int Height { get; }
    public int TotalLineCount => Lines.Count;
    public double AverageLineLength => Lines.Count > 0 ? Lines.Average(l => l.Length) : 0;
    public double AverageThickness => Lines.Count > 0 ? Lines.Average(l => l.Thickness) : 0;
    public double AverageStraightness => Lines.Count > 0 ? Lines.Average(l => l.Straightness) : 0;

    public LineStructure(IEnumerable<DetectedLine> lines, int width, int height)
    {
        Lines = lines.ToList().AsReadOnly();
        Width = width;
        Height = height;
    }
}
