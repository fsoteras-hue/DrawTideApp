using Xunit;
using FluentAssertions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Algorithms.Detection;
using DrawTideApp.Algorithms.Interfaces;

namespace DrawTideApp.Tests.Algorithms;

public class LineDetectionTests
{
    [Fact]
    public async Task HandDrawnLineDetector_ShouldDetectEdges_InSimpleImage()
    {
        // Arrange
        var detector = new HandDrawnLineDetector();
        using var image = CreateSimpleLineImage(100, 100);

        // Act
        var edgeMap = await detector.DetectEdgesAsync(image);

        // Assert
        edgeMap.Should().NotBeNull();
        edgeMap.Width.Should().Be(100);
        edgeMap.Height.Should().Be(100);
        edgeMap.HasEdges.Should().BeTrue();
    }

    [Fact]
    public async Task HandDrawnLineDetector_ShouldDetectLineStructure_InSimpleImage()
    {
        // Arrange
        var detector = new HandDrawnLineDetector();
        using var image = CreateSimpleLineImage(100, 100);

        // Act
        var lineStructure = await detector.DetectLineStructureAsync(image);

        // Assert
        lineStructure.Should().NotBeNull();
        lineStructure.Width.Should().Be(100);
        lineStructure.Height.Should().Be(100);
        lineStructure.Lines.Should().NotBeNull();
    }

    [Fact]
    public async Task HandDrawnLineDetector_ShouldRespectAnalysisOptions()
    {
        // Arrange
        var detector = new HandDrawnLineDetector();
        using var image = CreateSimpleLineImage(50, 50);
        var options = new LineAnalysisOptions
        {
            MinLineLength = 100, // Very high threshold
            MinStraightness = 0.9,
            MaxThickness = 1.0
        };

        // Act
        var lineStructure = await detector.DetectLineStructureAsync(image, options);

        // Assert
        lineStructure.Should().NotBeNull();
        lineStructure.Lines.Count.Should().Be(0); // Should find no lines due to strict criteria
    }

    [Fact]
    public void EdgeMap_ShouldCreateCorrectly_WithValidDimensions()
    {
        // Arrange & Act
        var edgeMap = new EdgeMap(50, 30);

        // Assert
        edgeMap.Width.Should().Be(50);
        edgeMap.Height.Should().Be(30);
        edgeMap.HasEdges.Should().BeFalse();
        edgeMap.EdgeCount.Should().Be(0);
    }

    [Fact]
    public void EdgeMap_ShouldSetAndGetEdges_Correctly()
    {
        // Arrange
        var edgeMap = new EdgeMap(10, 10);

        // Act
        edgeMap.SetEdge(5, 5, true);
        edgeMap.SetEdge(2, 3, true);

        // Assert
        edgeMap.IsEdge(5, 5).Should().BeTrue();
        edgeMap.IsEdge(2, 3).Should().BeTrue();
        edgeMap.IsEdge(0, 0).Should().BeFalse();
        edgeMap.EdgeCount.Should().Be(2);
        edgeMap.HasEdges.Should().BeTrue();
    }

    [Fact]
    public void LineStructureAnalyzer_ShouldAnalyze_EmptyEdgeMap()
    {
        // Arrange
        var analyzer = new LineStructureAnalyzer();
        var edgeMap = new EdgeMap(10, 10);
        var options = new LineAnalysisOptions();

        // Act
        var result = analyzer.AnalyzeStructure(edgeMap, options);

        // Assert
        result.Should().NotBeNull();
        result.Lines.Should().BeEmpty();
        result.TotalLineCount.Should().Be(0);
        result.AverageLineLength.Should().Be(0);
    }

    [Fact]
    public void DetectedLine_ShouldCalculateProperties_Correctly()
    {
        // Arrange
        var line = new DetectedLine
        {
            Points = new List<(int x, int y)> { (0, 0), (10, 0), (20, 0) },
            Length = 20.0,
            Thickness = 1.0,
            Straightness = 1.0,
            IsHorizontal = true,
            IsVertical = false
        };

        // Assert
        line.Points.Should().HaveCount(3);
        line.Length.Should().Be(20.0);
        line.IsDiagonal.Should().BeFalse();
        line.IsHorizontal.Should().BeTrue();
    }

    private static Image<Rgba32> CreateSimpleLineImage(int width, int height)
    {
        var image = new Image<Rgba32>(width, height);

        // Fill with white background
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image[x, y] = Color.White;
            }
        }

        // Draw a simple horizontal line in the middle
        var midY = height / 2;
        for (int x = width / 4; x < (3 * width) / 4; x++)
        {
            if (x >= 0 && x < width && midY >= 0 && midY < height)
            {
                image[x, midY] = Color.Black;
            }
        }

        return image;
    }
}
