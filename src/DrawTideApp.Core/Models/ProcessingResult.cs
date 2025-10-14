using DrawTideApp.Core.Services;

namespace DrawTideApp.Core.Models;

/// <summary>
/// Represents the result of a processing operation
/// </summary>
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

/// <summary>
/// Represents the result of batch processing operations
/// </summary>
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

/// <summary>
/// Contains metrics about processing operations
/// </summary>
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
