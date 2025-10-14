using System.Diagnostics;
using DrawTideApp.Core.Models;
using DrawTideApp.Core.Services;
using DrawTideApp.Core.Interfaces;
using DrawTideApp.Core.Exceptions;

namespace DrawTideApp.Core;

/// <summary>
/// Main entry point for image processing operations
/// </summary>
public class ImageProcessor
{
    private readonly IImageLoader _imageLoader;
    private readonly IImageSaver _imageSaver;
    private readonly IProcessingPipeline _pipeline;
    private readonly IDrawTideLogger _logger;

    public ImageProcessor(IImageLoader? imageLoader = null, IImageSaver? imageSaver = null,
        IProcessingPipeline? pipeline = null, IDrawTideLogger? logger = null)
    {
        _logger = logger ?? new ConsoleLogger();
        _imageLoader = imageLoader ?? new ImageLoader(logger: _logger);
        _imageSaver = imageSaver ?? new ImageSaver(_logger);
        _pipeline = pipeline ?? CreateDefaultPipeline();
    }

    public ProcessingResult ProcessImage(string inputPath, ProcessingOptions? options = null)
    {
        return ProcessImageAsync(inputPath, options).GetAwaiter().GetResult();
    }

    public ProcessingResult ProcessImage(byte[] imageData, ProcessingOptions? options = null)
    {
        return ProcessImageAsync(imageData, options).GetAwaiter().GetResult();
    }

    public async Task<ProcessingResult> ProcessImageAsync(string inputPath, ProcessingOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
            return ProcessingResult.CreateFailure("Input path cannot be null or empty");

        try
        {
            var imageData = await File.ReadAllBytesAsync(inputPath);
            return await ProcessImageAsync(imageData, options);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to read image file: {inputPath}", ex);
            return ProcessingResult.CreateFailure($"Cannot read image file: {ex.Message}");
        }
    }

    public async Task<ProcessingResult> ProcessImageAsync(byte[] imageData, ProcessingOptions? options = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var processingOptions = options ?? new ProcessingOptions();

        try
        {
            processingOptions.Validate();
        }
        catch (ArgumentException ex)
        {
            return ProcessingResult.CreateFailure($"Invalid processing options: {ex.Message}");
        }

        ProcessedImage? originalImage = null;
        ProcessedImage? processedImage = null;

        try
        {
            _logger.LogInfo("Starting image processing");

            // Load image
            originalImage = await _imageLoader.LoadImageAsync(imageData);
            _logger.LogInfo($"Loaded image: {originalImage.Width}x{originalImage.Height}");

            // Create metrics
            var metrics = new ProcessingMetrics
            {
                OriginalWidth = originalImage.Width,
                OriginalHeight = originalImage.Height,
                OriginalFileSize = imageData.Length
            };

            // Create cancellation token with timeout
            using var cts = new CancellationTokenSource(processingOptions.MaxProcessingTime);

            // Process image through pipeline
            processedImage = await _pipeline.ExecuteAsync(originalImage, processingOptions, cts.Token);

            // Save processed image
            var resultData = await _imageSaver.SaveImageAsync(processedImage, processingOptions.OutputQuality);

            // Update metrics
            metrics.ProcessedWidth = processedImage.Width;
            metrics.ProcessedHeight = processedImage.Height;
            metrics.ProcessedFileSize = resultData.Length;

            stopwatch.Stop();
            _logger.LogInfo($"Image processing completed in {stopwatch.Elapsed.TotalSeconds:F2} seconds");

            return ProcessingResult.CreateSuccess(resultData, metrics, stopwatch.Elapsed, processingOptions);
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            var message = $"Processing timeout after {processingOptions.MaxProcessingTime.TotalSeconds} seconds";
            _logger.LogWarning(message);
            return ProcessingResult.CreateFailure(message, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError("Image processing failed", ex);
            return ProcessingResult.CreateFailure($"Processing failed: {ex.Message}", stopwatch.Elapsed);
        }
        finally
        {
            originalImage?.Dispose();
            if (processedImage != originalImage)
                processedImage?.Dispose();
        }
    }

    public async Task<BatchProcessingResult> ProcessBatchAsync(IEnumerable<string> inputPaths, ProcessingOptions? options = null)
    {
        var tasks = inputPaths.Select(path => ProcessImageAsync(path, options));
        var results = await Task.WhenAll(tasks);
        return new BatchProcessingResult(results);
    }

    private IProcessingPipeline CreateDefaultPipeline()
    {
        var steps = new List<IProcessingStep>
        {
            new LineDetectionStep(logger: _logger),
            new PlaceholderProcessingStep()
        };

        return new BasicProcessingPipeline(steps, _logger);
    }
}
