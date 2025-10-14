using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Algorithms.Detection;

namespace DrawTideApp.Algorithms.Interfaces;

/// <summary>
/// Interface for line smoothing algorithms
/// </summary>
public interface ILineSmoother
{
    /// <summary>
    /// Smooths lines in the given image based on detected line structure
    /// </summary>
    /// <param name="image">The image to smooth</param>
    /// <param name="lineStructure">Detected line structure information</param>
    /// <param name="options">Smoothing options</param>
    /// <returns>Smoothed image</returns>
    Task<Image<Rgba32>> SmoothLinesAsync(Image<Rgba32> image, LineStructure lineStructure, SmoothingOptions options);

    /// <summary>
    /// Synchronous version of line smoothing
    /// </summary>
    Image<Rgba32> SmoothLines(Image<Rgba32> image, LineStructure lineStructure, SmoothingOptions options);
}

/// <summary>
/// Options for line smoothing operations
/// </summary>
public class SmoothingOptions
{
    /// <summary>
    /// Smoothing intensity level (0.1 to 3.0)
    /// </summary>
    public float Intensity { get; set; } = 1.0f;

    /// <summary>
    /// Preserve edge sharpness while smoothing (0.0 to 1.0)
    /// </summary>
    public float EdgePreservation { get; set; } = 0.7f;

    /// <summary>
    /// Maximum smoothing radius in pixels
    /// </summary>
    public int MaxRadius { get; set; } = 5;

    /// <summary>
    /// Minimum line length to consider for smoothing
    /// </summary>
    public int MinLineLength { get; set; } = 10;

    /// <summary>
    /// Whether to use adaptive smoothing based on line characteristics
    /// </summary>
    public bool UseAdaptiveSmoothing { get; set; } = true;

    /// <summary>
    /// Noise reduction level during smoothing
    /// </summary>
    public float NoiseReduction { get; set; } = 0.5f;

    public void Validate()
    {
        if (Intensity < 0.1f || Intensity > 3.0f)
            throw new ArgumentOutOfRangeException(nameof(Intensity), "Intensity must be between 0.1 and 3.0");

        if (EdgePreservation < 0.0f || EdgePreservation > 1.0f)
            throw new ArgumentOutOfRangeException(nameof(EdgePreservation), "Edge preservation must be between 0.0 and 1.0");

        if (MaxRadius < 1 || MaxRadius > 20)
            throw new ArgumentOutOfRangeException(nameof(MaxRadius), "Max radius must be between 1 and 20");

        if (MinLineLength < 1)
            throw new ArgumentOutOfRangeException(nameof(MinLineLength), "Min line length must be positive");

        if (NoiseReduction < 0.0f || NoiseReduction > 1.0f)
            throw new ArgumentOutOfRangeException(nameof(NoiseReduction), "Noise reduction must be between 0.0 and 1.0");
    }
}
