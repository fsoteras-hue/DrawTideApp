using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using DrawTideApp.Algorithms.Interfaces;
using DrawTideApp.Algorithms.Detection;

namespace DrawTideApp.Algorithms.Smoothing;

/// <summary>
/// Implements bilateral filtering for edge-preserving line smoothing
/// Maintains sharp boundaries while reducing noise and smoothing texture
/// </summary>
public class BilateralLineSmoother : ILineSmoother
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

        // Apply bilateral filtering with adaptive parameters
        ApplyBilateralFiltering(result, lineMask, lineStructure, options);

        return result;
    }

    private bool[,] CreateLineMask(LineStructure lineStructure, int width, int height, SmoothingOptions options)
    {
        var mask = new bool[width, height];

        foreach (var line in lineStructure.Lines)
        {
            if (line.Length < options.MinLineLength)
                continue;

            // Mark all pixels belonging to this line with expanded region
            foreach (var (x, y) in line.Points)
            {
                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    mask[x, y] = true;

                    // Expand based on line thickness and smoothing intensity
                    var expansionRadius = CalculateExpansionRadius(line, options);
                    ExpandMaskAround(mask, x, y, expansionRadius, width, height);
                }
            }
        }

        return mask;
    }

    private int CalculateExpansionRadius(DetectedLine line, SmoothingOptions options)
    {
        // Base expansion on line thickness and smoothing intensity
        var baseRadius = (int)(line.Thickness / 2) + 1;
        var intensityMultiplier = 0.5f + (options.Intensity * 0.5f);
        var adaptiveRadius = (int)(baseRadius * intensityMultiplier);

        return (int)MathF.Min(adaptiveRadius, options.MaxRadius);
    }

    private void ExpandMaskAround(bool[,] mask, int centerX, int centerY, int radius, int width, int height)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance <= radius)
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

    private void ApplyBilateralFiltering(Image<Rgba32> image, bool[,] lineMask, LineStructure lineStructure, SmoothingOptions options)
    {
        var width = image.Width;
        var height = image.Height;

        // Convert to working arrays for more efficient processing
        var originalPixels = new Rgba32[width * height];
        var filteredPixels = new Rgba32[width * height];

        // Extract pixel data
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                originalPixels[y * width + x] = image[x, y];
            }
        }

        // Apply bilateral filtering
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var index = y * width + x;

                if (lineMask[x, y])
                {
                    // Apply bilateral filter at this location
                    var parameters = CalculateBilateralParameters(x, y, lineStructure, options);
                    var filteredPixel = ApplyBilateralKernel(originalPixels, x, y, width, height, parameters);
                    filteredPixels[index] = filteredPixel;
                }
                else
                {
                    // Keep original pixels outside line areas
                    filteredPixels[index] = originalPixels[index];
                }
            }
        }

        // Apply results back to image
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                image[x, y] = filteredPixels[y * width + x];
            }
        }
    }

    private BilateralParameters CalculateBilateralParameters(int x, int y, LineStructure lineStructure, SmoothingOptions options)
    {
        // Base parameters from options
        var spatialSigma = options.Intensity * 2.0f;
        var intensitySigma = (1.0f - options.EdgePreservation) * 50.0f + 10.0f;
        var kernelRadius = (int)MathF.Min(options.MaxRadius, spatialSigma * 2);

        if (!options.UseAdaptiveSmoothing)
        {
            return new BilateralParameters
            {
                SpatialSigma = spatialSigma,
                IntensitySigma = intensitySigma,
                KernelRadius = kernelRadius
            };
        }

        // Find the line this pixel belongs to for adaptive parameters
        var containingLine = lineStructure.Lines.FirstOrDefault(line =>
            line.Points.Any(p => Math.Abs(p.x - x) <= 2 && Math.Abs(p.y - y) <= 2));

        if (containingLine != null)
        {
            // Adjust parameters based on line characteristics
            var thicknessFactor = MathF.Min((float)containingLine.Thickness / 10f, 2.0f);
            var straightnessFactor = (float)containingLine.Straightness;

            // More spatial smoothing for thicker lines, less for straighter lines
            spatialSigma *= (1.0f + thicknessFactor * 0.5f) * (2.0f - straightnessFactor);

            // Adjust intensity sigma to preserve edges better on straighter lines
            intensitySigma *= (1.0f + straightnessFactor * 0.3f);

            kernelRadius = (int)MathF.Min(spatialSigma * 2, options.MaxRadius);
        }

        return new BilateralParameters
        {
            SpatialSigma = spatialSigma,
            IntensitySigma = intensitySigma,
            KernelRadius = (int)kernelRadius
        };
    }

    private Rgba32 ApplyBilateralKernel(Rgba32[] pixels, int centerX, int centerY, int width, int height, BilateralParameters parameters)
    {
        var centerIndex = centerY * width + centerX;
        var centerPixel = pixels[centerIndex];

        float sumR = 0f, sumG = 0f, sumB = 0f, sumA = 0f;
        float weightSum = 0f;

        var spatialVariance = 2 * parameters.SpatialSigma * parameters.SpatialSigma;
        var intensityVariance = 2 * parameters.IntensitySigma * parameters.IntensitySigma;

        for (int dy = -parameters.KernelRadius; dy <= parameters.KernelRadius; dy++)
        {
            for (int dx = -parameters.KernelRadius; dx <= parameters.KernelRadius; dx++)
            {
                var sampleX = centerX + dx;
                var sampleY = centerY + dy;

                if (sampleX >= 0 && sampleX < width && sampleY >= 0 && sampleY < height)
                {
                    var sampleIndex = sampleY * width + sampleX;
                    var samplePixel = pixels[sampleIndex];

                    // Calculate spatial weight (Gaussian based on distance)
                    var spatialDistance = dx * dx + dy * dy;
                    var spatialWeight = MathF.Exp(-spatialDistance / spatialVariance);

                    // Calculate intensity weight (Gaussian based on color difference)
                    var intensityDistance = CalculateColorDistance(centerPixel, samplePixel);
                    var intensityWeight = MathF.Exp(-intensityDistance / intensityVariance);

                    // Combined bilateral weight
                    var bilateralWeight = spatialWeight * intensityWeight;

                    sumR += samplePixel.R * bilateralWeight;
                    sumG += samplePixel.G * bilateralWeight;
                    sumB += samplePixel.B * bilateralWeight;
                    sumA += samplePixel.A * bilateralWeight;
                    weightSum += bilateralWeight;
                }
            }
        }

        if (weightSum > 0)
        {
            var r = (byte)MathF.Round(sumR / weightSum);
            var g = (byte)MathF.Round(sumG / weightSum);
            var b = (byte)MathF.Round(sumB / weightSum);
            var a = (byte)MathF.Round(sumA / weightSum);

            return new Rgba32(r, g, b, a);
        }

        return centerPixel;
    }

    private float CalculateColorDistance(Rgba32 pixel1, Rgba32 pixel2)
    {
        // Calculate perceptual color distance (weighted RGB difference)
        var deltaR = pixel1.R - pixel2.R;
        var deltaG = pixel1.G - pixel2.G;
        var deltaB = pixel1.B - pixel2.B;

        // Use perceptual weighting for color difference
        return 0.299f * deltaR * deltaR + 0.587f * deltaG * deltaG + 0.114f * deltaB * deltaB;
    }
}

/// <summary>
/// Parameters for bilateral filtering
/// </summary>
public class BilateralParameters
{
    public float SpatialSigma { get; set; }
    public float IntensitySigma { get; set; }
    public int KernelRadius { get; set; }
}
