using Xunit;
using FluentAssertions;
using DrawTideApp.Core;
using DrawTideApp.Core.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Tests.Integration;

public class LineDetectionIntegrationTests
{
    [Fact]
    public async Task ImageProcessor_ShouldIncludeLineDetection_InProcessingPipeline()
    {
        // Arrange
        var processor = new ImageProcessor();
        var testImageData = CreateTestImageWithLines();

        // Act
        var result = await processor.ProcessImageAsync(testImageData);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.ProcessedImageData.Should().NotBeNull();
        result.Metrics.Should().NotBeNull();
    }

    [Fact]
    public async Task ImageProcessor_ShouldHandleLineDetection_WithDifferentIntensities()
    {
        // Arrange
        var processor = new ImageProcessor();
        var testImageData = CreateTestImageWithLines();

        // Test different intensities
        var intensities = new[] {
            SmoothingIntensity.Light,
            SmoothingIntensity.Medium,
            SmoothingIntensity.Heavy
        };

        foreach (var intensity in intensities)
        {
            // Act
            var options = new ProcessingOptions { Intensity = intensity };
            var result = await processor.ProcessImageAsync(testImageData, options);

            // Assert
            result.Should().NotBeNull();
            result.Success.Should().BeTrue($"Processing should succeed with {intensity} intensity");
            result.ProcessedImageData.Should().NotBeNull();
        }
    }

    [Fact]
    public void LineDetectionStep_ShouldBeApplicable_ForAllOptions()
    {
        // Arrange
        var step = new LineDetectionStep();
        var options = new ProcessingOptions();

        // Act
        var isApplicable = step.IsApplicable(options);

        // Assert
        isApplicable.Should().BeTrue();
        step.Name.Should().Be("Line Detection");
    }

    private byte[] CreateTestImageWithLines()
    {
        using var image = new Image<Rgba32>(200, 200);

        // Fill with white background
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                image[x, y] = Color.White;
            }
        }

        // Draw some simple lines
        // Horizontal line
        for (int x = 20; x < 180; x++)
        {
            image[x, 50] = Color.Black;
        }

        // Vertical line
        for (int y = 20; y < 180; y++)
        {
            image[100, y] = Color.Black;
        }

        // Diagonal line
        for (int i = 0; i < 100; i++)
        {
            var x = 50 + i;
            var y = 120 + i;
            if (x < image.Width && y < image.Height)
            {
                image[x, y] = Color.Black;
            }
        }

        using var memoryStream = new MemoryStream();
        image.SaveAsJpeg(memoryStream);
        return memoryStream.ToArray();
    }
}
