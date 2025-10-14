using DrawTideApp.Core.Interfaces;
using DrawTideApp.Core.Models;
using DrawTideApp.Algorithms.Detection;
using DrawTideApp.Algorithms.Interfaces;
using DrawTideApp.Core.Services;
using SixLabors.ImageSharp;

namespace DrawTideApp.Core.Services;

/// <summary>
/// Processing step that performs line detection and analysis on hand-drawn images
/// </summary>
public class LineDetectionStep : IProcessingStep
{
    private readonly ILineDetector _lineDetector;
    private readonly IDrawTideLogger _logger;

    public string Name => "Line Detection";

    public LineDetectionStep(ILineDetector? lineDetector = null, IDrawTideLogger? logger = null)
    {
        _lineDetector = lineDetector ?? new HandDrawnLineDetector();
        _logger = logger ?? new ConsoleLogger();
    }

    public async Task<ProcessedImage> ProcessAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken)
    {
        _logger.LogInfo("Starting line detection analysis");

        try
        {
            using var cloneImage = input.ImageData.Clone();

            // Perform line structure analysis
            var analysisOptions = CreateAnalysisOptions(options);
            var lineStructure = await _lineDetector.DetectLineStructureAsync(cloneImage, analysisOptions);

            _logger.LogInfo($"Line detection completed: {lineStructure.TotalLineCount} lines detected");
            _logger.LogInfo($"Average line length: {lineStructure.AverageLineLength:F1}px");
            _logger.LogInfo($"Average straightness: {lineStructure.AverageStraightness:F2}");

            // For now, return the original image unchanged
            // In Phase 2.2, we'll use this line structure data for smoothing
            return input;
        }
        catch (Exception ex)
        {
            _logger.LogError("Line detection failed", ex);
            throw new InvalidOperationException($"Line detection failed: {ex.Message}", ex);
        }
    }

    public ProcessedImage Process(ProcessedImage input, ProcessingOptions options)
    {
        return ProcessAsync(input, options, CancellationToken.None).GetAwaiter().GetResult();
    }

    public bool IsApplicable(ProcessingOptions options)
    {
        // Line detection is applicable for all processing intensities
        return true;
    }

    private LineAnalysisOptions CreateAnalysisOptions(ProcessingOptions options)
    {
        // Configure line analysis based on processing intensity
        return options.Intensity switch
        {
            SmoothingIntensity.Light => new LineAnalysisOptions
            {
                MinLineLength = 20,
                MinStraightness = 0.15,
                MaxThickness = 15.0
            },
            SmoothingIntensity.Medium => new LineAnalysisOptions
            {
                MinLineLength = 15,
                MinStraightness = 0.25,
                MaxThickness = 30.0
            },
            SmoothingIntensity.Heavy => new LineAnalysisOptions
            {
                MinLineLength = 10,
                MinStraightness = 0.35,
                MaxThickness = 50.0
            },
            _ => new LineAnalysisOptions()
        };
    }
}
