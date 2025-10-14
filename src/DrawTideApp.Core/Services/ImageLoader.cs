using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Core.Models;
using DrawTideApp.Core.Exceptions;
using ImageProcessingException = DrawTideApp.Core.Exceptions.ImageProcessingException;

namespace DrawTideApp.Core.Services;

/// <summary>
/// Interface for image loading operations
/// </summary>
public interface IImageLoader
{
    Task<ProcessedImage> LoadImageAsync(string filePath);
    Task<ProcessedImage> LoadImageAsync(byte[] imageData);
    ProcessedImage LoadImage(string filePath);
    ProcessedImage LoadImage(byte[] imageData);
}

/// <summary>
/// Loads and validates JPEG images for processing
/// </summary>
public class ImageLoader : IImageLoader
{
    private readonly IImageValidator _validator;
    private readonly IDrawTideLogger _logger;

    public ImageLoader(IImageValidator? validator = null, IDrawTideLogger? logger = null)
    {
        _validator = validator ?? new ImageValidator();
        _logger = logger ?? new ConsoleLogger();
    }

    public async Task<ProcessedImage> LoadImageAsync(string filePath)
    {
        return await Task.Run(() => LoadImage(filePath));
    }

    public async Task<ProcessedImage> LoadImageAsync(byte[] imageData)
    {
        return await Task.Run(() => LoadImage(imageData));
    }

    public ProcessedImage LoadImage(string filePath)
    {
        _logger.LogInfo($"Loading image from: {filePath}");

        var validation = _validator.ValidateImageFile(filePath);
        if (!validation.IsValid)
            throw new ImageValidationException(validation.ErrorMessage!);

        try
        {
            var imageData = File.ReadAllBytes(filePath);
            return LoadImage(imageData);
        }
        catch (Exception ex) when (ex is not ImageValidationException)
        {
            _logger.LogError($"Failed to load image from file: {filePath}", ex);
            throw new ImageProcessingException($"Cannot load image: {ex.Message}", ex);
        }
    }

    public ProcessedImage LoadImage(byte[] imageData)
    {
        var validation = _validator.ValidateImageData(imageData);
        if (!validation.IsValid)
            throw new ImageValidationException(validation.ErrorMessage!);

        try
        {
            var image = Image.Load<Rgba32>(imageData);
            var processedImage = new ProcessedImage(image);

            // Extract metadata
            try
            {
                var jpegMetadata = image.Metadata.GetJpegMetadata();
                processedImage.Metadata.OriginalFormat = "JPEG";
                processedImage.Metadata.OriginalQuality = jpegMetadata.Quality;
            }
            catch
            {
                // Not a JPEG or metadata not available
                processedImage.Metadata.OriginalFormat = "Unknown";
                processedImage.Metadata.OriginalQuality = 0;
            }

            processedImage.Metadata.ProcessedAt = DateTime.UtcNow;

            _logger.LogInfo($"Successfully loaded image: {image.Width}x{image.Height}");
            return processedImage;
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to load image from byte array", ex);
            throw new ImageProcessingException($"Cannot load image: {ex.Message}", ex);
        }
    }
}
