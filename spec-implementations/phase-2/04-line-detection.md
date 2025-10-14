# Phase 2.1: Line Detection Algorithms

## Overview

Implement sophisticated line detection algorithms specifically optimized for hand-drawn black and white images. This component identifies and analyzes line structures, distinguishing between intentional artistic elements and noise.

## Prerequisites

- Phase 1 completed (project setup, JPEG I/O, core processor)
- ImageSharp library available
- Test images with various line styles prepared

## Implementation Steps

### Step 1: Edge Detection Foundation

```csharp
// DrawTideApp.Algorithms/Detection/EdgeDetector.cs
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace DrawTideApp.Algorithms.Detection
{
    public interface IEdgeDetector
    {
        Task<EdgeMap> DetectEdgesAsync(ProcessedImage image, EdgeDetectionOptions options);
        EdgeMap DetectEdges(ProcessedImage image, EdgeDetectionOptions options);
    }
    
    public class CannyEdgeDetector : IEdgeDetector
    {
        private readonly IDrawTideLogger _logger;
        
        public CannyEdgeDetector(IDrawTideLogger? logger = null)
        {
            _logger = logger ?? new ConsoleLogger();
        }
        
        public async Task<EdgeMap> DetectEdgesAsync(ProcessedImage image, EdgeDetectionOptions options)
        {
            return await Task.Run(() => DetectEdges(image, options));
        }
        
        public EdgeMap DetectEdges(ProcessedImage image, EdgeDetectionOptions options)
        {
            _logger.LogDebug("Starting Canny edge detection");
            
            var width = image.Width;
            var height = image.Height;
            var edgeMap = new EdgeMap(width, height);
            
            // Convert to grayscale intensity array
            var grayscale = ConvertToGrayscale(image.ImageData);
            
            // Step 1: Apply Gaussian blur to reduce noise
            var blurred = ApplyGaussianBlur(grayscale, width, height, options.BlurSigma);
            
            // Step 2: Calculate gradients
            var (gradientX, gradientY, magnitude, direction) = CalculateGradients(blurred, width, height);
            
            // Step 3: Non-maximum suppression
            var suppressed = ApplyNonMaximumSuppression(magnitude, direction, width, height);
            
            // Step 4: Double threshold and edge tracking
            ApplyDoubleThreshold(suppressed, edgeMap, options.LowThreshold, options.HighThreshold, width, height);
            
            _logger.LogDebug($"Edge detection completed. Found {edgeMap.EdgePixelCount} edge pixels");
            return edgeMap;
        }
        
        private float[] ConvertToGrayscale(Image<Rgba32> image)
        {
            var pixels = new float[image.Width * image.Height];
            
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    var pixel = image[x, y];
                    // Luminance formula for grayscale conversion
                    var gray = 0.299f * pixel.R + 0.587f * pixel.G + 0.114f * pixel.B;
                    pixels[y * image.Width + x] = gray / 255f;
                }
            }
            
            return pixels;
        }
        
        private float[] ApplyGaussianBlur(float[] input, int width, int height, float sigma)
        {
            var output = new float[width * height];
            var kernelSize = (int)(sigma * 3) * 2 + 1;
            var kernel = CreateGaussianKernel(kernelSize, sigma);
            var offset = kernelSize / 2;
            
            // Horizontal pass
            var temp = new float[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float sum = 0f;
                    float weightSum = 0f;
                    
                    for (int i = 0; i < kernelSize; i++)
                    {
                        int sampleX = x + i - offset;
                        if (sampleX >= 0 && sampleX < width)
                        {
                            sum += input[y * width + sampleX] * kernel[i];
                            weightSum += kernel[i];
                        }
                    }
                    
                    temp[y * width + x] = weightSum > 0 ? sum / weightSum : 0;
                }
            }
            
            // Vertical pass
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float sum = 0f;
                    float weightSum = 0f;
                    
                    for (int i = 0; i < kernelSize; i++)
                    {
                        int sampleY = y + i - offset;
                        if (sampleY >= 0 && sampleY < height)
                        {
                            sum += temp[sampleY * width + x] * kernel[i];
                            weightSum += kernel[i];
                        }
                    }
                    
                    output[y * width + x] = weightSum > 0 ? sum / weightSum : 0;
                }
            }
            
            return output;
        }
        
        private float[] CreateGaussianKernel(int size, float sigma)
        {
            var kernel = new float[size];
            var offset = size / 2;
            var twoSigmaSquared = 2 * sigma * sigma;
            
            for (int i = 0; i < size; i++)
            {
                var x = i - offset;
                kernel[i] = (float)(Math.Exp(-(x * x) / twoSigmaSquared) / Math.Sqrt(Math.PI * twoSigmaSquared));
            }
            
            return kernel;
        }
        
        private (float[] gx, float[] gy, float[] magnitude, float[] direction) CalculateGradients(float[] input, int width, int height)
        {
            var gx = new float[width * height];
            var gy = new float[width * height];
            var magnitude = new float[width * height];
            var direction = new float[width * height];
            
            // Sobel operators
            var sobelX = new float[,] { { -1, 0, 1 }, { -2, 0, 2 }, { -1, 0, 1 } };
            var sobelY = new float[,] { { -1, -2, -1 }, { 0, 0, 0 }, { 1, 2, 1 } };
            
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    float gradX = 0, gradY = 0;
                    
                    for (int ky = -1; ky <= 1; ky++)
                    {
                        for (int kx = -1; kx <= 1; kx++)
                        {
                            var pixelValue = input[(y + ky) * width + (x + kx)];
                            gradX += pixelValue * sobelX[ky + 1, kx + 1];
                            gradY += pixelValue * sobelY[ky + 1, kx + 1];
                        }
                    }
                    
                    var index = y * width + x;
                    gx[index] = gradX;
                    gy[index] = gradY;
                    magnitude[index] = (float)Math.Sqrt(gradX * gradX + gradY * gradY);
                    direction[index] = (float)Math.Atan2(gradY, gradX);
                }
            }
            
            return (gx, gy, magnitude, direction);
        }
        
        private float[] ApplyNonMaximumSuppression(float[] magnitude, float[] direction, int width, int height)
        {
            var suppressed = new float[width * height];
            
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    var index = y * width + x;
                    var angle = direction[index];
                    var mag = magnitude[index];
                    
                    // Normalize angle to 0-180 degrees
                    var normalizedAngle = ((angle * 180 / Math.PI) + 180) % 180;
                    
                    float neighbor1, neighbor2;
                    
                    if ((normalizedAngle >= 0 && normalizedAngle < 22.5) || (normalizedAngle >= 157.5 && normalizedAngle <= 180))
                    {
                        // Horizontal edge
                        neighbor1 = magnitude[y * width + (x - 1)];
                        neighbor2 = magnitude[y * width + (x + 1)];
                    }
                    else if (normalizedAngle >= 22.5 && normalizedAngle < 67.5)
                    {
                        // Diagonal edge (\)
                        neighbor1 = magnitude[(y - 1) * width + (x + 1)];
                        neighbor2 = magnitude[(y + 1) * width + (x - 1)];
                    }
                    else if (normalizedAngle >= 67.5 && normalizedAngle < 112.5)
                    {
                        // Vertical edge
                        neighbor1 = magnitude[(y - 1) * width + x];
                        neighbor2 = magnitude[(y + 1) * width + x];
                    }
                    else
                    {
                        // Diagonal edge (/)
                        neighbor1 = magnitude[(y - 1) * width + (x - 1)];
                        neighbor2 = magnitude[(y + 1) * width + (x + 1)];
                    }
                    
                    suppressed[index] = (mag >= neighbor1 && mag >= neighbor2) ? mag : 0;
                }
            }
            
            return suppressed;
        }
        
        private void ApplyDoubleThreshold(float[] suppressed, EdgeMap edgeMap, float lowThreshold, float highThreshold, int width, int height)
        {
            var strongEdges = new bool[width * height];
            var weakEdges = new bool[width * height];
            
            // Apply thresholds
            for (int i = 0; i < suppressed.Length; i++)
            {
                if (suppressed[i] >= highThreshold)
                    strongEdges[i] = true;
                else if (suppressed[i] >= lowThreshold)
                    weakEdges[i] = true;
            }
            
            // Edge tracking by hysteresis
            var visited = new bool[width * height];
            
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    var index = y * width + x;
                    if (strongEdges[index] && !visited[index])
                    {
                        TrackEdge(x, y, strongEdges, weakEdges, visited, edgeMap, width, height);
                    }
                }
            }
        }
        
        private void TrackEdge(int startX, int startY, bool[] strongEdges, bool[] weakEdges, bool[] visited, EdgeMap edgeMap, int width, int height)
        {
            var stack = new Stack<(int x, int y)>();
            stack.Push((startX, startY));
            
            while (stack.Count > 0)
            {
                var (x, y) = stack.Pop();
                var index = y * width + x;
                
                if (visited[index] || x < 0 || x >= width || y < 0 || y >= height)
                    continue;
                
                visited[index] = true;
                
                if (strongEdges[index] || weakEdges[index])
                {
                    edgeMap.SetEdge(x, y, true);
                    
                    // Check 8-connected neighbors
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            
                            int nx = x + dx;
                            int ny = y + dy;
                            
                            if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                            {
                                stack.Push((nx, ny));
                            }
                        }
                    }
                }
            }
        }
    }
    
    public class EdgeDetectionOptions
    {
        public float BlurSigma { get; set; } = 1.0f;
        public float LowThreshold { get; set; } = 0.05f;
        public float HighThreshold { get; set; } = 0.15f;
    }
    
    public class EdgeMap
    {
        private readonly bool[,] _edges;
        public int Width { get; }
        public int Height { get; }
        public int EdgePixelCount { get; private set; }
        
        public EdgeMap(int width, int height)
        {
            Width = width;
            Height = height;
            _edges = new bool[width, height];
        }
        
        public bool IsEdge(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return false;
            return _edges[x, y];
        }
        
        public void SetEdge(int x, int y, bool isEdge)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return;
                
            var wasEdge = _edges[x, y];
            _edges[x, y] = isEdge;
            
            if (isEdge && !wasEdge)
                EdgePixelCount++;
            else if (!isEdge && wasEdge)
                EdgePixelCount--;
        }
        
        public IEnumerable<(int x, int y)> GetEdgePixels()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_edges[x, y])
                        yield return (x, y);
                }
            }
        }
    }
}
```

### Step 2: Line Structure Analysis

```csharp
// DrawTideApp.Algorithms/Detection/LineStructureAnalyzer.cs
namespace DrawTideApp.Algorithms.Detection
{
    public class LineStructureAnalyzer
    {
        private readonly IDrawTideLogger _logger;
        
        public LineStructureAnalyzer(IDrawTideLogger? logger = null)
        {
            _logger = logger ?? new ConsoleLogger();
        }
        
        public async Task<LineStructure> AnalyzeStructureAsync(EdgeMap edgeMap, LineAnalysisOptions options)
        {
            return await Task.Run(() => AnalyzeStructure(edgeMap, options));
        }
        
        public LineStructure AnalyzeStructure(EdgeMap edgeMap, LineAnalysisOptions options)
        {
            _logger.LogDebug("Starting line structure analysis");
            
            var components = FindConnectedComponents(edgeMap);
            var lines = new List<DetectedLine>();
            
            foreach (var component in components)
            {
                if (component.Count < options.MinLineLength)
                    continue;
                    
                var line = AnalyzeComponent(component, options);
                if (line != null)
                    lines.Add(line);
            }
            
            _logger.LogDebug($"Found {lines.Count} line structures");
            return new LineStructure(lines, edgeMap.Width, edgeMap.Height);
        }
        
        private List<List<(int x, int y)>> FindConnectedComponents(EdgeMap edgeMap)
        {
            var visited = new bool[edgeMap.Width, edgeMap.Height];
            var components = new List<List<(int x, int y)>>();
            
            for (int y = 0; y < edgeMap.Height; y++)
            {
                for (int x = 0; x < edgeMap.Width; x++)
                {
                    if (edgeMap.IsEdge(x, y) && !visited[x, y])
                    {
                        var component = new List<(int x, int y)>();
                        FloodFill(edgeMap, x, y, visited, component);
                        components.Add(component);
                    }
                }
            }
            
            return components;
        }
        
        private void FloodFill(EdgeMap edgeMap, int startX, int startY, bool[,] visited, List<(int x, int y)> component)
        {
            var stack = new Stack<(int x, int y)>();
            stack.Push((startX, startY));
            
            while (stack.Count > 0)
            {
                var (x, y) = stack.Pop();
                
                if (x < 0 || x >= edgeMap.Width || y < 0 || y >= edgeMap.Height || visited[x, y] || !edgeMap.IsEdge(x, y))
                    continue;
                
                visited[x, y] = true;
                component.Add((x, y));
                
                // Check 8-connected neighbors
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        stack.Push((x + dx, y + dy));
                    }
                }
            }
        }
        
        private DetectedLine? AnalyzeComponent(List<(int x, int y)> component, LineAnalysisOptions options)
        {
            if (component.Count < 2)
                return null;
            
            // Calculate basic properties
            var minX = component.Min(p => p.x);
            var maxX = component.Max(p => p.x);
            var minY = component.Min(p => p.y);
            var maxY = component.Max(p => p.y);
            
            var width = maxX - minX + 1;
            var height = maxY - minY + 1;
            var length = Math.Max(width, height);
            
            if (length < options.MinLineLength)
                return null;
            
            // Calculate thickness (average distance from center line)
            var centerX = (minX + maxX) / 2.0;
            var centerY = (minY + maxY) / 2.0;
            
            var avgThickness = component.Select(p => 
                Math.Min(
                    Math.Abs(p.x - centerX) * 2,
                    Math.Abs(p.y - centerY) * 2
                )).Average();
            
            // Calculate straightness (how close to a straight line)
            var straightness = CalculateStraightness(component);
            
            return new DetectedLine
            {
                Points = component,
                BoundingBox = new Rectangle(minX, minY, width, height),
                Length = length,
                Thickness = avgThickness,
                Straightness = straightness,
                IsHorizontal = width > height,
                IsVertical = height > width
            };
        }
        
        private double CalculateStraightness(List<(int x, int y)> points)
        {
            if (points.Count < 3)
                return 1.0; // Perfect straightness for very short lines
            
            // Fit a line using least squares
            var n = points.Count;
            var sumX = points.Sum(p => (double)p.x);
            var sumY = points.Sum(p => (double)p.y);
            var sumXY = points.Sum(p => (double)p.x * p.y);
            var sumXX = points.Sum(p => (double)p.x * p.x);
            
            var slope = (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
            var intercept = (sumY - slope * sumX) / n;
            
            // Calculate average deviation from the fitted line
            var totalDeviation = points.Sum(p =>
            {
                var expectedY = slope * p.x + intercept;
                return Math.Abs(p.y - expectedY);
            });
            
            var avgDeviation = totalDeviation / n;
            var maxDeviation = Math.Max(1.0, points.Max(p => Math.Max(Math.Abs(p.x - sumX / n), Math.Abs(p.y - sumY / n))));
            
            // Return straightness as 1.0 - (normalized deviation)
            return Math.Max(0.0, 1.0 - (avgDeviation / maxDeviation));
        }
    }
    
    public class LineAnalysisOptions
    {
        public int MinLineLength { get; set; } = 10;
        public double MinStraightness { get; set; } = 0.3;
        public double MaxThickness { get; set; } = 50.0;
    }
    
    public class DetectedLine
    {
        public List<(int x, int y)> Points { get; set; } = new();
        public Rectangle BoundingBox { get; set; }
        public double Length { get; set; }
        public double Thickness { get; set; }
        public double Straightness { get; set; }
        public bool IsHorizontal { get; set; }
        public bool IsVertical { get; set; }
        public bool IsDiagonal => !IsHorizontal && !IsVertical;
    }
    
    public class LineStructure
    {
        public IReadOnlyList<DetectedLine> Lines { get; }
        public int Width { get; }
        public int Height { get; }
        public int TotalLineCount => Lines.Count;
        public double AverageLineLength => Lines.Count > 0 ? Lines.Average(l => l.Length) : 0;
        public double AverageThickness => Lines.Count > 0 ? Lines.Average(l => l.Thickness) : 0;
        
        public LineStructure(IEnumerable<DetectedLine> lines, int width, int height)
        {
            Lines = lines.ToList().AsReadOnly();
            Width = width;
            Height = height;
        }
    }
}
```

### Step 3: Line Detection Processing Step

```csharp
// DrawTideApp.Core/Services/LineDetectionStep.cs
namespace DrawTideApp.Core.Services
{
    public class LineDetectionStep : IProcessingStep
    {
        public string Name => "Line Detection";
        
        private readonly IEdgeDetector _edgeDetector;
        private readonly LineStructureAnalyzer _analyzer;
        private readonly IDrawTideLogger _logger;
        
        public LineDetectionStep(IEdgeDetector? edgeDetector = null, LineStructureAnalyzer? analyzer = null, IDrawTideLogger? logger = null)
        {
            _logger = logger ?? new ConsoleLogger();
            _edgeDetector = edgeDetector ?? new CannyEdgeDetector(_logger);
            _analyzer = analyzer ?? new LineStructureAnalyzer(_logger);
        }
        
        public async Task<ProcessedImage> ProcessAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default)
        {
            _logger.LogInfo("Executing line detection step");
            
            var edgeOptions = new EdgeDetectionOptions
            {
                BlurSigma = GetBlurSigma(options.Intensity),
                LowThreshold = 0.05f,
                HighThreshold = 0.15f
            };
            
            var lineOptions = new LineAnalysisOptions
            {
                MinLineLength = 5,
                MinStraightness = 0.2,
                MaxThickness = 50.0
            };
            
            // Detect edges
            var edgeMap = await _edgeDetector.DetectEdgesAsync(input, edgeOptions);
            
            // Analyze line structure
            var lineStructure = await _analyzer.AnalyzeStructureAsync(edgeMap, lineOptions);
            
            // Store analysis results in custom metrics
            input.Metadata.CustomProperties["EdgePixelCount"] = edgeMap.EdgePixelCount.ToString();
            input.Metadata.CustomProperties["LineCount"] = lineStructure.TotalLineCount.ToString();
            input.Metadata.CustomProperties["AverageLineLength"] = lineStructure.AverageLineLength.ToString("F2");
            input.Metadata.CustomProperties["AverageThickness"] = lineStructure.AverageThickness.ToString("F2");
            
            _logger.LogInfo($"Line detection completed: {lineStructure.TotalLineCount} lines detected");
            return input;
        }
        
        public ProcessedImage Process(ProcessedImage input, ProcessingOptions options)
        {
            return ProcessAsync(input, options).GetAwaiter().GetResult();
        }
        
        public bool IsApplicable(ProcessingOptions options)
        {
            return true; // Line detection is always applicable
        }
        
        private float GetBlurSigma(SmoothingIntensity intensity)
        {
            return intensity switch
            {
                SmoothingIntensity.Light => 0.8f,
                SmoothingIntensity.Medium => 1.0f,
                SmoothingIntensity.Heavy => 1.4f,
                _ => 1.0f
            };
        }
    }
}
```

## Acceptance Criteria

- [ ] Successfully detect edges in hand-drawn images using Canny algorithm
- [ ] Identify connected line components with accurate measurements
- [ ] Calculate line properties (length, thickness, straightness) correctly
- [ ] Handle various line styles and orientations
- [ ] Process images within performance targets (< 1 second for 1080p)
- [ ] Provide detailed metrics about detected line structures
- [ ] Integrate seamlessly with processing pipeline
- [ ] Pass all unit tests with edge cases

## Estimated Time

- **Duration**: 4-5 days
- **Effort**: 32-40 hours

## Dependencies

- Completed Phase 1 foundation
- Mathematical operations for edge detection
- Connected component analysis algorithms

## Risks and Mitigations

- **Risk**: False line detection in noisy images
  - *Mitigation*: Implement adaptive thresholding and noise filtering
- **Risk**: Performance issues with large images
  - *Mitigation*: Use optimized algorithms and consider parallel processing

## Next Steps

- Proceed to line smoothing algorithms (05-line-smoothing.md)
- Add specialized detection for different drawing styles
- Implement machine learning-based line classification
