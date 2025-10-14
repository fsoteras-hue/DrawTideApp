using SixLabors.ImageSharp;
using DrawTideApp.Algorithms.Detection;

namespace DrawTideApp.Algorithms.Interfaces;

/// <summary>
/// Interface for line detection algorithms
/// </summary>
public interface ILineDetector
{
    /// <summary>
    /// Detects line structures in the given image
    /// </summary>
    /// <param name="image">The image to analyze</param>
    /// <param name="options">Optional analysis parameters</param>
    /// <returns>Detected line structure analysis</returns>
    Task<LineStructure> DetectLineStructureAsync(Image image, LineAnalysisOptions? options = null);

    /// <summary>
    /// Detects edges in the given image
    /// </summary>
    /// <param name="image">The image to analyze</param>
    /// <returns>Edge map representation</returns>
    Task<EdgeMap> DetectEdgesAsync(Image image);
}
