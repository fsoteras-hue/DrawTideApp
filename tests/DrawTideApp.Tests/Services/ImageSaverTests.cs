using DrawTideApp.Core.Services;
using DrawTideApp.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using FluentAssertions;

namespace DrawTideApp.Tests.Services;

public class ImageSaverTests : IDisposable
{
    private readonly ImageSaver _imageSaver;
    private readonly ProcessedImage _testImage;
    private readonly List<string> _tempFiles = new();

    public ImageSaverTests()
    {
        _imageSaver = new ImageSaver();
        _testImage = CreateTestProcessedImage();
    }

    [Fact]
    public void SaveImage_ValidImage_ReturnsValidJpegData()
    {
        // Act
        var result = _imageSaver.SaveImage(_testImage, 90);

        // Assert
        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);

        // Verify it's valid JPEG data by trying to load it
        using var loadedImage = Image.Load(result);
        loadedImage.Width.Should().Be(_testImage.Width);
        loadedImage.Height.Should().Be(_testImage.Height);
    }

    [Fact]
    public async Task SaveImageAsync_ValidImage_ReturnsValidJpegData()
    {
        // Act
        var result = await _imageSaver.SaveImageAsync(_testImage, 85);

        // Assert
        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);

        // Verify it's valid JPEG data
        using var loadedImage = Image.Load(result);
        loadedImage.Width.Should().Be(_testImage.Width);
        loadedImage.Height.Should().Be(_testImage.Height);
    }

    [Fact]
    public void SaveImage_ToFile_CreatesValidFile()
    {
        // Arrange
        var outputPath = GetTempFilePath(".jpg");

        // Act
        _imageSaver.SaveImage(_testImage, outputPath, 80);

        // Assert
        File.Exists(outputPath).Should().BeTrue();

        var fileInfo = new FileInfo(outputPath);
        fileInfo.Length.Should().BeGreaterThan(0);

        // Verify the saved file is a valid image
        using var loadedImage = Image.Load(outputPath);
        loadedImage.Width.Should().Be(_testImage.Width);
        loadedImage.Height.Should().Be(_testImage.Height);
    }

    [Fact]
    public async Task SaveImageAsync_ToFile_CreatesValidFile()
    {
        // Arrange
        var outputPath = GetTempFilePath(".jpg");

        // Act
        await _imageSaver.SaveImageAsync(_testImage, outputPath, 95);

        // Assert
        File.Exists(outputPath).Should().BeTrue();

        // Verify the saved file is a valid image
        using var loadedImage = Image.Load(outputPath);
        loadedImage.Width.Should().Be(_testImage.Width);
        loadedImage.Height.Should().Be(_testImage.Height);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-1)]
    public void SaveImage_InvalidQuality_ThrowsArgumentOutOfRangeException(int quality)
    {
        // Act & Assert
        var action = () => _imageSaver.SaveImage(_testImage, quality);
        action.Should().Throw<ArgumentOutOfRangeException>()
            .WithMessage("*Quality must be between 1 and 100*");
    }

    [Fact]
    public void SaveImage_NullImage_ThrowsArgumentNullException()
    {
        // Act & Assert
        var action = () => _imageSaver.SaveImage(null!, 85);
        action.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    public void SaveImage_ValidQualityRange_ProducesValidOutput(int quality)
    {
        // Act
        var result = _imageSaver.SaveImage(_testImage, quality);

        // Assert
        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);

        // Verify it's still a valid image
        using var loadedImage = Image.Load(result);
        loadedImage.Width.Should().Be(_testImage.Width);
        loadedImage.Height.Should().Be(_testImage.Height);
    }

    private ProcessedImage CreateTestProcessedImage()
    {
        var image = new Image<Rgba32>(200, 150);

        // Create a test pattern - diagonal lines
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if ((x + y) % 10 == 0)
                    image[x, y] = Color.Black;
                else
                    image[x, y] = Color.White;
            }
        }

        return new ProcessedImage(image);
    }

    private string GetTempFilePath(string extension)
    {
        var tempPath = Path.ChangeExtension(Path.GetTempFileName(), extension);
        _tempFiles.Add(tempPath);
        return tempPath;
    }

    public void Dispose()
    {
        _testImage?.Dispose();

        // Clean up temp files
        foreach (var file in _tempFiles)
        {
            if (File.Exists(file))
            {
                try
                {
                    File.Delete(file);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }
    }
}
