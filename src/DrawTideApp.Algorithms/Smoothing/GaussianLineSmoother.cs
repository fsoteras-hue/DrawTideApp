using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Algorithms.Interfaces;
using DrawTideApp.Algorithms.Detection;

namespace DrawTideApp.Algorithms.Smoothing;

/// <summary>
/// Implements Gaussian blur-based line smoothing optimized for hand-drawn images
/// </summary>
public class GaussianLineSmoother : ILineSmoother
{
    public async Task<Image<Rgba32>> SmoothLinesAsync(Image<Rgba32> image, LineStructure lineStructure, SmoothingOptions options)
    {
        return await Task.Run(() => SmoothLines(image, lineStructure, options));
    }

    public Image<Rgba32> SmoothLines(Image<Rgba32> image, LineStructure lineStructure, SmoothingOptions options)
    {
        options.Validate();

        var result = image.Clone();

        // Create line mask from detected lines
        var lineMask = CreateLineMask(lineStructure, image.Width, image.Height, options);

        // Apply Gaussian smoothing with adaptive parameters
        ApplyAdaptiveGaussianSmoothing(result, lineMask, lineStructure, options);

        return result;
    }

    private bool[,] CreateLineMask(LineStructure lineStructure, int width, int height, SmoothingOptions options)
    {
        var mask = new bool[width, height];

        foreach (var line in lineStructure.Lines)
        {
            if (line.Length < options.MinLineLength)
                continue;

            // Mark all pixels belonging to this line
            foreach (var (x, y) in line.Points)
            {
                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    mask[x, y] = true;

                    // Expand line mask based on thickness
                    var expansionRadius = Math.Min((int)(line.Thickness / 2) + 1, options.MaxRadius);
                    ExpandMaskAround(mask, x, y, expansionRadius, width, height);
                }
            }
        }

        return mask;
    }

    private void ExpandMaskAround(bool[,] mask, int centerX, int centerY, int radius, int width, int height)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance <= (double)radius)
                {
                    var x = centerX + dx;
                    var y = centerY + dy;

                    if (x >= 0 && x < width && y >= 0 && y < height)
                    {
                        mask[x, y] = true;
                    }
                }
            }
        }
    }

    private void ApplyAdaptiveGaussianSmoothing(Image<Rgba32> image, bool[,] lineMask, LineStructure lineStructure, SmoothingOptions options)
    {
        var width = image.Width;
        var height = image.Height;

        // Convert to working arrays
        var originalR = new float[width * height];
        var originalG = new float[width * height];
        var originalB = new float[width * height];
        var originalA = new float[width * height];

        var smoothedR = new float[width * height];
        var smoothedG = new float[width * height];
        var smoothedB = new float[width * height];
        var smoothedA = new float[width * height];

        // Extract pixel data
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var pixel = image[x, y];
                var index = y * width + x;

                originalR[index] = pixel.R / 255f;
                originalG[index] = pixel.G / 255f;
                originalB[index] = pixel.B / 255f;
                originalA[index] = pixel.A / 255f;
            }
        }

        // Apply Gaussian smoothing
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var index = y * width + x;

                if (lineMask[x, y])
                {
                    // Calculate adaptive sigma based on local line characteristics
                    var sigma = CalculateAdaptiveSigma(x, y, lineStructure, options);

                    // Apply Gaussian blur at this location
                    var (r, g, b, a) = ApplyGaussianKernel(originalR, originalG, originalB, originalA,
                        x, y, width, height, sigma);

                    smoothedR[index] = r;
                    smoothedG[index] = g;
                    smoothedB[index] = b;
                    smoothedA[index] = a;
                }
                else
                {
                    // Keep original pixels outside line areas
                    smoothedR[index] = originalR[index];
                    smoothedG[index] = originalG[index];
                    smoothedB[index] = originalB[index];
                    smoothedA[index] = originalA[index];
                }
            }
        }

        // Apply results back to image
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var index = y * width + x;

                var r = (byte)Math.Clamp(smoothedR[index] * 255f, 0, 255);
                var g = (byte)Math.Clamp(smoothedG[index] * 255f, 0, 255);
                var b = (byte)Math.Clamp(smoothedB[index] * 255f, 0, 255);
                var a = (byte)Math.Clamp(smoothedA[index] * 255f, 0, 255);

                image[x, y] = new Rgba32(r, g, b, a);
            }
        }
    }

    private float CalculateAdaptiveSigma(int x, int y, LineStructure lineStructure, SmoothingOptions options)
    {
        var baseSigma = options.Intensity;

        if (!options.UseAdaptiveSmoothing)
            return baseSigma;

        // Find the line this pixel belongs to
        var containingLine = lineStructure.Lines.FirstOrDefault(line =>
            line.Points.Any(p => Math.Abs(p.x - x) <= 2 && Math.Abs(p.y - y) <= 2));

        if (containingLine == null)
            return baseSigma;

        // Adjust sigma based on line characteristics
        var thicknessFactor = MathF.Min((float)containingLine.Thickness / 10f, 2.0f);
        var straightnessFactor = (float)containingLine.Straightness;

        // More smoothing for thicker, less straight lines
        var adaptiveSigma = baseSigma * (1.0f + thicknessFactor * (1.0f - straightnessFactor));

        var maxRadius = (float)options.MaxRadius;
        return MathF.Max(0.3f, MathF.Min(adaptiveSigma, maxRadius));
    }

    private (float r, float g, float b, float a) ApplyGaussianKernel(
        float[] originalR, float[] originalG, float[] originalB, float[] originalA,
        int centerX, int centerY, int width, int height, float sigma)
    {
        var kernelSize = Math.Max(3, (int)(sigma * 3) * 2 + 1);
        var offset = kernelSize / 2;

        var sumR = 0f;
        var sumG = 0f;
        var sumB = 0f;
        var sumA = 0f;
        var weightSum = 0f;

        var twoSigmaSquared = 2 * sigma * sigma;

        for (int ky = -offset; ky <= offset; ky++)
        {
            for (int kx = -offset; kx <= offset; kx++)
            {
                var sampleX = centerX + kx;
                var sampleY = centerY + ky;

                if (sampleX >= 0 && sampleX < width && sampleY >= 0 && sampleY < height)
                {
                    var distance = kx * kx + ky * ky;
                    var weight = (float)Math.Exp(-distance / (double)twoSigmaSquared);

                    var index = sampleY * width + sampleX;

                    sumR += originalR[index] * weight;
                    sumG += originalG[index] * weight;
                    sumB += originalB[index] * weight;
                    sumA += originalA[index] * weight;
                    weightSum += weight;
                }
            }
        }

        return weightSum > 0
            ? (sumR / weightSum, sumG / weightSum, sumB / weightSum, sumA / weightSum)
            : (originalR[centerY * width + centerX], originalG[centerY * width + centerX],
               originalB[centerY * width + centerX], originalA[centerY * width + centerX]);
    }
}
