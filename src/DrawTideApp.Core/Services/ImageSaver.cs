using SixLabors.ImageSharp.Formats.Jpeg;
using DrawTideApp.Core.Models;
using ImageProcessingException = DrawTideApp.Core.Exceptions.ImageProcessingException;

namespace DrawTideApp.Core.Services;

/// <summary>
/// Interface for image saving operations
/// </summary>
public interface IImageSaver
{
    Task<byte[]> SaveImageAsync(ProcessedImage image, int quality = 85);
    Task SaveImageAsync(ProcessedImage image, string outputPath, int quality = 85);
    byte[] SaveImage(ProcessedImage image, int quality = 85);
    void SaveImage(ProcessedImage image, string outputPath, int quality = 85);
}

/// <summary>
/// Saves processed images as JPEG files
/// </summary>
public class ImageSaver : IImageSaver
{
    private readonly IDrawTideLogger _logger;

    public ImageSaver(IDrawTideLogger? logger = null)
    {
        _logger = logger ?? new ConsoleLogger();
    }

    public async Task<byte[]> SaveImageAsync(ProcessedImage image, int quality = 85)
    {
        return await Task.Run(() => SaveImage(image, quality));
    }

    public async Task SaveImageAsync(ProcessedImage image, string outputPath, int quality = 85)
    {
        var imageData = await SaveImageAsync(image, quality);
        await File.WriteAllBytesAsync(outputPath, imageData);
        _logger.LogInfo($"Image saved to: {outputPath}");
    }

    public byte[] SaveImage(ProcessedImage image, int quality = 85)
    {
        if (image == null)
            throw new ArgumentNullException(nameof(image));

        ValidateQuality(quality);

        try
        {
            using var memoryStream = new MemoryStream();
            var encoder = new JpegEncoder
            {
                Quality = quality
            };

            image.ImageData.Save(memoryStream, encoder);

            _logger.LogInfo($"Image encoded to JPEG with quality {quality}");
            return memoryStream.ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to save image", ex);
            throw new ImageProcessingException($"Cannot save image: {ex.Message}", ex);
        }
    }

    public void SaveImage(ProcessedImage image, string outputPath, int quality = 85)
    {
        var imageData = SaveImage(image, quality);
        File.WriteAllBytes(outputPath, imageData);
        _logger.LogInfo($"Image saved to: {outputPath}");
    }

    private static void ValidateQuality(int quality)
    {
        if (quality < 1 || quality > 100)
            throw new ArgumentOutOfRangeException(nameof(quality), "Quality must be between 1 and 100");
    }
}
