using DrawTideApp.Core.Services;
using DrawTideApp.Core.Exceptions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using FluentAssertions;

namespace DrawTideApp.Tests.Services;

public class ImageLoaderTests : IDisposable
{
    private readonly ImageLoader _imageLoader;
    private readonly string _testImagePath;

    public ImageLoaderTests()
    {
        _imageLoader = new ImageLoader();
        _testImagePath = CreateTestJpegImage();
    }

    [Fact]
    public void LoadImage_ValidJpegFile_ReturnsProcessedImage()
    {
        // Act
        var result = _imageLoader.LoadImage(_testImagePath);

        // Assert
        result.Should().NotBeNull();
        result.Width.Should().BeGreaterThan(0);
        result.Height.Should().BeGreaterThan(0);
        result.Metadata.Should().NotBeNull();

        // Cleanup
        result.Dispose();
    }

    [Fact]
    public void LoadImage_InvalidFilePath_ThrowsException()
    {
        // Act & Assert
        var action = () => _imageLoader.LoadImage("nonexistent.jpg");
        action.Should().Throw<ImageValidationException>()
            .WithMessage("*not found*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void LoadImage_InvalidPath_ThrowsArgumentException(string path)
    {
        // Act & Assert
        var action = () => _imageLoader.LoadImage(path);
        action.Should().Throw<ImageValidationException>()
            .WithMessage("*cannot be null or empty*");
    }

    [Fact]
    public async Task LoadImageAsync_ValidFile_ReturnsProcessedImage()
    {
        // Act
        var result = await _imageLoader.LoadImageAsync(_testImagePath);

        // Assert
        result.Should().NotBeNull();
        result.Width.Should().BeGreaterThan(0);
        result.Height.Should().BeGreaterThan(0);

        // Cleanup
        result.Dispose();
    }

    [Fact]
    public void LoadImage_ValidByteArray_ReturnsProcessedImage()
    {
        // Arrange
        var imageBytes = File.ReadAllBytes(_testImagePath);

        // Act
        var result = _imageLoader.LoadImage(imageBytes);

        // Assert
        result.Should().NotBeNull();
        result.Width.Should().BeGreaterThan(0);
        result.Height.Should().BeGreaterThan(0);

        // Cleanup
        result.Dispose();
    }

    [Fact]
    public void LoadImage_EmptyByteArray_ThrowsException()
    {
        // Act & Assert
        var action = () => _imageLoader.LoadImage(Array.Empty<byte>());
        action.Should().Throw<ImageValidationException>()
            .WithMessage("*cannot be null or empty*");
    }

    private string CreateTestJpegImage()
    {
        var tempPath = Path.GetTempFileName();
        var jpegPath = Path.ChangeExtension(tempPath, ".jpg");

        using var image = new Image<Rgba32>(100, 100);

        // Create a simple pattern for testing
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if ((x + y) % 20 < 10)
                    image[x, y] = Color.Black;
                else
                    image[x, y] = Color.White;
            }
        }

        image.SaveAsJpeg(jpegPath);

        // Clean up the original temp file
        if (File.Exists(tempPath))
            File.Delete(tempPath);

        return jpegPath;
    }

    public void Dispose()
    {
        if (File.Exists(_testImagePath))
            File.Delete(_testImagePath);
    }
}
