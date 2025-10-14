using DrawTideApp.Core.Models;
using DrawTideApp.Core.Exceptions;

namespace DrawTideApp.Core.Services;

/// <summary>
/// Interface for image validation operations
/// </summary>
public interface IImageValidator
{
    ValidationResult ValidateImageFile(string filePath);
    ValidationResult ValidateImageData(byte[] imageData);
    ValidationResult ValidateImageSize(int width, int height);
}

/// <summary>
/// Validates image files and data for processing
/// </summary>
public class ImageValidator : IImageValidator
{
    private readonly ProcessingOptions _defaultOptions;
    private readonly IDrawTideLogger _logger;

    public ImageValidator(ProcessingOptions? options = null, IDrawTideLogger? logger = null)
    {
        _defaultOptions = options ?? new ProcessingOptions();
        _logger = logger ?? new ConsoleLogger();
    }

    public ValidationResult ValidateImageFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return ValidationResult.Failure("File path cannot be null or empty");

        if (!File.Exists(filePath))
            return ValidationResult.Failure($"File not found: {filePath}");

        var fileInfo = new FileInfo(filePath);
        if (fileInfo.Length == 0)
            return ValidationResult.Failure("File is empty");

        // Check file size (max 100MB)
        if (fileInfo.Length > 100 * 1024 * 1024)
            return ValidationResult.Failure("File too large (max 100MB)");

        // Validate extension
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        if (extension != ".jpg" && extension != ".jpeg")
            return ValidationResult.Failure("Only JPEG files are supported");

        return ValidationResult.Success();
    }

    public ValidationResult ValidateImageData(byte[] imageData)
    {
        if (imageData == null || imageData.Length == 0)
            return ValidationResult.Failure("Image data cannot be null or empty");

        try
        {
            using var image = SixLabors.ImageSharp.Image.Load(imageData);
            return ValidateImageSize(image.Width, image.Height);
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to load image data", ex);
            return ValidationResult.Failure($"Invalid image data: {ex.Message}");
        }
    }

    public ValidationResult ValidateImageSize(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return ValidationResult.Failure("Invalid image dimensions");

        if (width > _defaultOptions.MaxImageSize || height > _defaultOptions.MaxImageSize)
            return ValidationResult.Failure($"Image too large (max {_defaultOptions.MaxImageSize}x{_defaultOptions.MaxImageSize})");

        return ValidationResult.Success();
    }
}

/// <summary>
/// Represents the result of a validation operation
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; }
    public string? ErrorMessage { get; }

    private ValidationResult(bool isValid, string? errorMessage = null)
    {
        IsValid = isValid;
        ErrorMessage = errorMessage;
    }

    public static ValidationResult Success() => new(true);
    public static ValidationResult Failure(string errorMessage) => new(false, errorMessage);
}

/// <summary>
/// Processing options for image operations
/// </summary>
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

/// <summary>
/// Smoothing intensity levels
/// </summary>
public enum SmoothingIntensity
{
    Light = 1,
    Medium = 5,
    Heavy = 10
}

/// <summary>
/// Noise reduction levels
/// </summary>
public enum NoiseReductionLevel
{
    None,
    Light,
    Medium,
    Heavy,
    Auto
}
