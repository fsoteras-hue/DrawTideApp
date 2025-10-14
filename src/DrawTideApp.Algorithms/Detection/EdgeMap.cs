using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Algorithms.Detection;

/// <summary>
/// Represents edge information for an image
/// </summary>
public class EdgeMap
{
    private readonly bool[,] _edges;
    public int Width { get; }
    public int Height { get; }
    public int EdgePixelCount { get; private set; }

    /// <summary>
    /// Gets the total number of edge pixels
    /// </summary>
    public int EdgeCount => EdgePixelCount;

    /// <summary>
    /// Gets whether there are any edges in this map
    /// </summary>
    public bool HasEdges => EdgePixelCount > 0;

    public EdgeMap(int width, int height)
    {
        Width = width;
        Height = height;
        _edges = new bool[width, height];
    }

    public bool IsEdge(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return false;
        return _edges[x, y];
    }

    public void SetEdge(int x, int y, bool isEdge)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        var wasEdge = _edges[x, y];
        _edges[x, y] = isEdge;

        if (isEdge && !wasEdge)
            EdgePixelCount++;
        else if (!isEdge && wasEdge)
            EdgePixelCount--;
    }

    public IEnumerable<(int x, int y)> GetEdgePixels()
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (_edges[x, y])
                    yield return (x, y);
            }
        }
    }

    /// <summary>
    /// Creates an image visualization of the edge map
    /// </summary>
    public Image<Rgba32> ToImage()
    {
        var image = new Image<Rgba32>(Width, Height);

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                image[x, y] = _edges[x, y] ? Color.White : Color.Black;
            }
        }

        return image;
    }
}

/// <summary>
/// Options for edge detection algorithms
/// </summary>
public class EdgeDetectionOptions
{
    /// <summary>
    /// Gaussian blur sigma for noise reduction
    /// </summary>
    public float BlurSigma { get; set; } = 1.0f;

    /// <summary>
    /// Low threshold for edge detection (0.0-1.0)
    /// </summary>
    public float LowThreshold { get; set; } = 0.05f;

    /// <summary>
    /// High threshold for edge detection (0.0-1.0)
    /// </summary>
    public float HighThreshold { get; set; } = 0.15f;

    /// <summary>
    /// Whether to optimize for hand-drawn lines
    /// </summary>
    public bool OptimizeForHandDrawn { get; set; } = true;
}
