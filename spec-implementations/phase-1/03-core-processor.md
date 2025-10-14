# Phase 1.3: Core ImageProcessor Class

## Overview

Implement the main ImageProcessor class that serves as the primary entry point for the library. This class orchestrates the entire image processing pipeline.

## Prerequisites

- Project setup completed (01-project-setup.md)
- JPEG I/O implementation completed (02-jpeg-io.md)
- Core services and models available

## Implementation Steps

### Step 1: Processing Options Configuration

```csharp
// DrawTideApp.Core/Models/ProcessingOptions.cs
namespace DrawTideApp.Core.Models
{
    public class ProcessingOptions
    {
        public SmoothingIntensity Intensity { get; set; } = SmoothingIntensity.Medium;
        public int OutputQuality { get; set; } = 85;
        public bool PreserveMetadata { get; set; } = true;
        public NoiseReductionLevel NoiseReduction { get; set; } = NoiseReductionLevel.Auto;
        public int MaxImageSize { get; set; } = 4096;
        public bool EnableParallelProcessing { get; set; } = true;
        public TimeSpan MaxProcessingTime { get; set; } = TimeSpan.FromMinutes(5);
        
        public void Validate()
        {
            if (OutputQuality < 1 || OutputQuality > 100)
                throw new ArgumentOutOfRangeException(nameof(OutputQuality), "Quality must be between 1 and 100");
                
            if (MaxImageSize < 64 || MaxImageSize > 8192)
                throw new ArgumentOutOfRangeException(nameof(MaxImageSize), "Max image size must be between 64 and 8192");
                
            if (MaxProcessingTime <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(MaxProcessingTime), "Max processing time must be positive");
        }
    }
    
    public enum SmoothingIntensity
    {
        Light = 1,
        Medium = 5,
        Heavy = 10
    }
    
    public enum NoiseReductionLevel
    {
        None,
        Light,
        Medium,
        Heavy,
        Auto
    }
}
```

### Step 2: Processing Result Models

```csharp
// DrawTideApp.Core/Models/ProcessingResult.cs
namespace DrawTideApp.Core.Models
{
    public class ProcessingResult
    {
        public bool Success { get; }
        public byte[] ProcessedImageData { get; }
        public ProcessingMetrics Metrics { get; }
        public string? ErrorMessage { get; }
        public TimeSpan ProcessingTime { get; }
        public ProcessingOptions UsedOptions { get; }
        
        private ProcessingResult(bool success, byte[]? imageData = null, ProcessingMetrics? metrics = null, 
            string? errorMessage = null, TimeSpan processingTime = default, ProcessingOptions? usedOptions = null)
        {
            Success = success;
            ProcessedImageData = imageData ?? Array.Empty<byte>();
            Metrics = metrics ?? new ProcessingMetrics();
            ErrorMessage = errorMessage;
            ProcessingTime = processingTime;
            UsedOptions = usedOptions ?? new ProcessingOptions();
        }
        
        public static ProcessingResult CreateSuccess(byte[] imageData, ProcessingMetrics metrics, 
            TimeSpan processingTime, ProcessingOptions usedOptions)
        {
            return new ProcessingResult(true, imageData, metrics, null, processingTime, usedOptions);
        }
        
        public static ProcessingResult CreateFailure(string errorMessage, TimeSpan processingTime = default)
        {
            return new ProcessingResult(false, null, null, errorMessage, processingTime);
        }
    }
    
    public class BatchProcessingResult
    {
        public IReadOnlyList<ProcessingResult> Results { get; }
        public int SuccessCount => Results.Count(r => r.Success);
        public int FailureCount => Results.Count(r => !r.Success);
        public TimeSpan TotalProcessingTime => TimeSpan.FromTicks(Results.Sum(r => r.ProcessingTime.Ticks));
        public bool AllSuccessful => Results.All(r => r.Success);
        
        public BatchProcessingResult(IEnumerable<ProcessingResult> results)
        {
            Results = results.ToList().AsReadOnly();
        }
    }
    
    public class ProcessingMetrics
    {
        public int OriginalWidth { get; set; }
        public int OriginalHeight { get; set; }
        public int ProcessedWidth { get; set; }
        public int ProcessedHeight { get; set; }
        public long OriginalFileSize { get; set; }
        public long ProcessedFileSize { get; set; }
        public double CompressionRatio => OriginalFileSize > 0 ? (double)ProcessedFileSize / OriginalFileSize : 0;
        public Dictionary<string, object> CustomMetrics { get; set; } = new();
        
        public void AddCustomMetric(string key, object value)
        {
            CustomMetrics[key] = value;
        }
    }
}
```

### Step 3: Processing Pipeline Interface

```csharp
// DrawTideApp.Core/Interfaces/IProcessingPipeline.cs
namespace DrawTideApp.Core.Interfaces
{
    public interface IProcessingPipeline
    {
        Task<ProcessedImage> ExecuteAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default);
        ProcessedImage Execute(ProcessedImage input, ProcessingOptions options);
    }
    
    public interface IProcessingStep
    {
        string Name { get; }
        Task<ProcessedImage> ProcessAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default);
        ProcessedImage Process(ProcessedImage input, ProcessingOptions options);
        bool IsApplicable(ProcessingOptions options);
    }
}
```

### Step 4: Basic Processing Pipeline

```csharp
// DrawTideApp.Core/Services/BasicProcessingPipeline.cs
namespace DrawTideApp.Core.Services
{
    public class BasicProcessingPipeline : IProcessingPipeline
    {
        private readonly IReadOnlyList<IProcessingStep> _steps;
        private readonly IDrawTideLogger _logger;
        
        public BasicProcessingPipeline(IEnumerable<IProcessingStep> steps, IDrawTideLogger? logger = null)
        {
            _steps = steps.ToList().AsReadOnly();
            _logger = logger ?? new ConsoleLogger();
        }
        
        public async Task<ProcessedImage> ExecuteAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default)
        {
            _logger.LogInfo($"Starting processing pipeline with {_steps.Count} steps");
            
            var current = input;
            var stepNumber = 1;
            
            foreach (var step in _steps.Where(s => s.IsApplicable(options)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                _logger.LogDebug($"Executing step {stepNumber}: {step.Name}");
                
                try
                {
                    var previous = current;
                    current = await step.ProcessAsync(current, options, cancellationToken);
                    
                    // Dispose previous image if it's not the original input
                    if (previous != input)
                        previous.Dispose();
                        
                    stepNumber++;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Step {step.Name} failed", ex);
                    throw new ImageProcessingException($"Processing step '{step.Name}' failed: {ex.Message}", ex);
                }
            }
            
            _logger.LogInfo("Processing pipeline completed successfully");
            return current;
        }
        
        public ProcessedImage Execute(ProcessedImage input, ProcessingOptions options)
        {
            return ExecuteAsync(input, options).GetAwaiter().GetResult();
        }
    }
}
```

### Step 5: Main ImageProcessor Implementation

```csharp
// DrawTideApp.Core/ImageProcessor.cs
namespace DrawTideApp.Core
{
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
                // Placeholder steps - will be implemented in Phase 2
                // new NoiseReductionStep(),
                // new LineDetectionStep(),
                // new LineSmoothingStep()
            };
            
            return new BasicProcessingPipeline(steps, _logger);
        }
    }
}
```

### Step 6: Placeholder Processing Step

```csharp
// DrawTideApp.Core/Services/PlaceholderProcessingStep.cs
namespace DrawTideApp.Core.Services
{
    /// <summary>
    /// Placeholder processing step for Phase 1 - simply passes through the image unchanged
    /// </summary>
    public class PlaceholderProcessingStep : IProcessingStep
    {
        public string Name => "Placeholder";
        
        public Task<ProcessedImage> ProcessAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(input);
        }
        
        public ProcessedImage Process(ProcessedImage input, ProcessingOptions options)
        {
            return input;
        }
        
        public bool IsApplicable(ProcessingOptions options)
        {
            return true; // Always applicable for testing
        }
    }
}
```

### Step 7: Integration Tests

```csharp
// DrawTideApp.Tests/ImageProcessorIntegrationTests.cs
namespace DrawTideApp.Tests
{
    public class ImageProcessorIntegrationTests : IDisposable
    {
        private readonly ImageProcessor _processor;
        private readonly string _testImagePath;
        
        public ImageProcessorIntegrationTests()
        {
            _processor = new ImageProcessor();
            _testImagePath = CreateTestJpegImage();
        }
        
        [Fact]
        public async Task ProcessImageAsync_ValidImage_ReturnsSuccess()
        {
            // Arrange
            var options = new ProcessingOptions
            {
                Intensity = SmoothingIntensity.Light,
                OutputQuality = 90
            };
            
            // Act
            var result = await _processor.ProcessImageAsync(_testImagePath, options);
            
            // Assert
            Assert.True(result.Success);
            Assert.True(result.ProcessedImageData.Length > 0);
            Assert.True(result.ProcessingTime > TimeSpan.Zero);
            Assert.Equal(90, result.UsedOptions.OutputQuality);
        }
        
        [Fact]
        public async Task ProcessBatchAsync_MultipleImages_ProcessesAll()
        {
            // Arrange
            var imagePaths = new[] { _testImagePath, _testImagePath, _testImagePath };
            
            // Act
            var result = await _processor.ProcessBatchAsync(imagePaths);
            
            // Assert
            Assert.Equal(3, result.Results.Count);
            Assert.True(result.AllSuccessful);
            Assert.Equal(3, result.SuccessCount);
            Assert.Equal(0, result.FailureCount);
        }
        
        [Fact]
        public async Task ProcessImageAsync_InvalidOptions_ReturnsFailure()
        {
            // Arrange
            var options = new ProcessingOptions
            {
                OutputQuality = 150 // Invalid quality
            };
            
            // Act
            var result = await _processor.ProcessImageAsync(_testImagePath, options);
            
            // Assert
            Assert.False(result.Success);
            Assert.Contains("Invalid processing options", result.ErrorMessage);
        }
        
        private string CreateTestJpegImage()
        {
            var tempPath = Path.GetTempFileName();
            var jpegPath = Path.ChangeExtension(tempPath, ".jpg");
            
            using var image = new Image<Rgba32>(200, 200);
            // Draw some simple lines for testing
            for (int y = 0; y < image.Height; y += 20)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    image[x, y] = Color.Black;
                }
            }
            
            image.Save(jpegPath);
            File.Delete(tempPath);
            return jpegPath;
        }
        
        public void Dispose()
        {
            if (File.Exists(_testImagePath))
                File.Delete(_testImagePath);
        }
    }
}
```

## Acceptance Criteria

- [ ] ImageProcessor class successfully loads and saves JPEG images
- [ ] Processing options are validated and applied correctly
- [ ] Error handling works gracefully for invalid inputs
- [ ] Batch processing handles multiple images concurrently
- [ ] Processing metrics are captured accurately
- [ ] Timeout mechanism prevents hanging operations
- [ ] Memory is properly disposed after processing
- [ ] All integration tests pass

## Estimated Time

- **Duration**: 2-3 days
- **Effort**: 16-24 hours

## Dependencies

- Completed JPEG I/O implementation
- Core models and services

## Risks and Mitigations

- **Risk**: Memory leaks during batch processing
  - *Mitigation*: Implement proper IDisposable pattern, add memory monitoring tests
- **Risk**: Pipeline complexity for future expansion
  - *Mitigation*: Use simple, extensible interface design

## Next Steps

- Proceed to basic line detection (04-line-detection.md)
- Add performance benchmarking tests
- Implement actual processing steps in Phase 2
