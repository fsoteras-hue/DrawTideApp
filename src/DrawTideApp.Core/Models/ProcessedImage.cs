using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Core.Models;

/// <summary>
/// Represents a processed image with metadata and resource management
/// </summary>
public class ProcessedImage : IDisposable
{
    private bool _disposed = false;

    public Image<Rgba32> ImageData { get; private set; }
    public int Width => ImageData.Width;
    public int Height => ImageData.Height;
    public ImageMetadata Metadata { get; set; }

    public ProcessedImage(Image<Rgba32> imageData)
    {
        ImageData = imageData ?? throw new ArgumentNullException(nameof(imageData));
        Metadata = new ImageMetadata();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                ImageData?.Dispose();
            }
            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Contains metadata information about an image
/// </summary>
public class ImageMetadata
{
    public string? OriginalFormat { get; set; }
    public int OriginalQuality { get; set; }
    public DateTime ProcessedAt { get; set; }
    public Dictionary<string, string> CustomProperties { get; set; } = new();
}
