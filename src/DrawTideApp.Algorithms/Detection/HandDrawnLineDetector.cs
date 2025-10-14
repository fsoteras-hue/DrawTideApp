using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Algorithms.Interfaces;
using DrawTideApp.Algorithms.Detection;

namespace DrawTideApp.Algorithms.Detection;

/// <summary>
/// Complete line detection implementation using Canny edge detection and structure analysis
/// </summary>
public class HandDrawnLineDetector : ILineDetector
{
    private readonly CannyEdgeDetector _edgeDetector;
    private readonly LineStructureAnalyzer _structureAnalyzer;

    public HandDrawnLineDetector()
    {
        _edgeDetector = new CannyEdgeDetector();
        _structureAnalyzer = new LineStructureAnalyzer();
    }

    /// <summary>
    /// Detects line structures in hand-drawn images
    /// </summary>
    public async Task<LineStructure> DetectLineStructureAsync(Image image, LineAnalysisOptions? options = null)
    {
        options ??= new LineAnalysisOptions
        {
            MinLineLength = 15,      // Slightly longer for hand drawings
            MinStraightness = 0.25,  // Lower threshold for hand drawings
            MaxThickness = 30.0      // Allow for varied pen pressure
        };

        // Configure edge detection for hand drawings
        var edgeOptions = new EdgeDetectionOptions
        {
            LowThreshold = 0.05f,  // Lower for hand drawings
            HighThreshold = 0.15f, // Lower for hand drawings
            BlurSigma = 1.2f       // Slightly more blur for hand drawings
        };

        // First detect edges using Canny algorithm
        var edgeMap = await _edgeDetector.DetectEdgesAsync((Image<Rgba32>)image, edgeOptions);

        // Then analyze the structure of detected edges
        return await _structureAnalyzer.AnalyzeStructureAsync(edgeMap, options);
    }

    /// <summary>
    /// Detects edges using Canny edge detection
    /// </summary>
    public async Task<EdgeMap> DetectEdgesAsync(Image image)
    {
        var edgeOptions = new EdgeDetectionOptions
        {
            LowThreshold = 0.05f,
            HighThreshold = 0.15f,
            BlurSigma = 1.2f
        };

        return await _edgeDetector.DetectEdgesAsync((Image<Rgba32>)image, edgeOptions);
    }
}
