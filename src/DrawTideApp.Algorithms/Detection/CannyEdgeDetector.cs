using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Algorithms.Detection;

/// <summary>
/// Interface for edge detection algorithms
/// </summary>
public interface IEdgeDetector
{
    Task<EdgeMap> DetectEdgesAsync(Image<Rgba32> image, EdgeDetectionOptions options);
    EdgeMap DetectEdges(Image<Rgba32> image, EdgeDetectionOptions options);
}

/// <summary>
/// Canny edge detection optimized for hand-drawn images
/// </summary>
public class CannyEdgeDetector : IEdgeDetector
{
    public async Task<EdgeMap> DetectEdgesAsync(Image<Rgba32> image, EdgeDetectionOptions options)
    {
        return await Task.Run(() => DetectEdges(image, options));
    }

    public EdgeMap DetectEdges(Image<Rgba32> image, EdgeDetectionOptions options)
    {
        var width = image.Width;
        var height = image.Height;
        var edgeMap = new EdgeMap(width, height);

        // Convert to grayscale intensity array
        var grayscale = ConvertToGrayscale(image);

        // Step 1: Apply Gaussian blur to reduce noise
        var blurred = ApplyGaussianBlur(grayscale, width, height, options.BlurSigma);

        // Step 2: Calculate gradients
        var (gradientX, gradientY, magnitude, direction) = CalculateGradients(blurred, width, height);

        // Step 3: Non-maximum suppression
        var suppressed = ApplyNonMaximumSuppression(magnitude, direction, width, height);

        // Step 4: Double threshold and edge tracking
        ApplyDoubleThreshold(suppressed, edgeMap, options.LowThreshold, options.HighThreshold, width, height);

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
        var kernelSize = Math.Max(3, (int)(sigma * 3) * 2 + 1);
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
