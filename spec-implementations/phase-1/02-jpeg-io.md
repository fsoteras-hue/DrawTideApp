# Phase 1.2: JPEG Input/Output Implementation

## Overview

Implement the core JPEG image loading and saving functionality using ImageSharp library. This forms the foundation for all image processing operations.

## Prerequisites

- Project setup completed (01-project-setup.md)
- ImageSharp NuGet package installed
- Test JPEG images available for validation

## Implementation Steps

### Step 1: Create Image Models

```csharp
// DrawTideApp.Core/Models/ProcessedImage.cs
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Core.Models
{
    public class ProcessedImage : IDisposable
    {
        public Image<Rgba32> ImageData { get; private set; }
        public int Width => ImageData.Width;
        public int Height => ImageData.Height;
        public ImageMetadata Metadata { get; set; }
        
        public ProcessedImage(Image<Rgba32> imageData)
        {
            ImageData = imageData ?? throw new ArgumentNullException(nameof(imageData));
            Metadata = new ImageMetadata();
        }
        
        public void Dispose()
        {
            ImageData?.Dispose();
        }
    }
    
    public class ImageMetadata
    {
        public string? OriginalFormat { get; set; }
        public int OriginalQuality { get; set; }
        public DateTime ProcessedAt { get; set; }
        public Dictionary<string, string> CustomProperties { get; set; } = new();
    }
}
```

### Step 2: Image Validation Service

```csharp
// DrawTideApp.Core/Services/ImageValidator.cs
using SixLabors.ImageSharp;

namespace DrawTideApp.Core.Services
{
    public interface IImageValidator
    {
        ValidationResult ValidateImageFile(string filePath);
        ValidationResult ValidateImageData(byte[] imageData);
        ValidationResult ValidateImageSize(int width, int height);
    }
    
    public class ImageValidator : IImageValidator
    {
        private readonly ProcessingOptions _defaultOptions;
        private readonly IDrawTideLogger _logger;
        
        public ImageValidator(ProcessingOptions? options = null, IDrawTideLogger? logger = null)
        {
            _defaultOptions = options ?? new ProcessingOptions();
            _logger = logger ?? new ConsoleLogger();
        }
        
        public ValidationResult ValidateImageFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return ValidationResult.Failure("File path cannot be null or empty");
                
            if (!File.Exists(filePath))
                return ValidationResult.Failure($"File not found: {filePath}");
                
            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length == 0)
                return ValidationResult.Failure("File is empty");
                
            // Check file size (max 100MB)
            if (fileInfo.Length > 100 * 1024 * 1024)
                return ValidationResult.Failure("File too large (max 100MB)");
                
            // Validate extension
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg")
                return ValidationResult.Failure("Only JPEG files are supported");
                
            return ValidationResult.Success();
        }
        
        public ValidationResult ValidateImageData(byte[] imageData)
        {
            if (imageData == null || imageData.Length == 0)
                return ValidationResult.Failure("Image data cannot be null or empty");
                
            try
            {
                using var image = Image.Load(imageData);
                return ValidateImageSize(image.Width, image.Height);
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to load image data", ex);
                return ValidationResult.Failure($"Invalid image data: {ex.Message}");
            }
        }
        
        public ValidationResult ValidateImageSize(int width, int height)
        {
            if (width <= 0 || height <= 0)
                return ValidationResult.Failure("Invalid image dimensions");
                
            if (width > _defaultOptions.MaxImageSize || height > _defaultOptions.MaxImageSize)
                return ValidationResult.Failure($"Image too large (max {_defaultOptions.MaxImageSize}x{_defaultOptions.MaxImageSize})");
                
            return ValidationResult.Success();
        }
    }
    
    public class ValidationResult
    {
        public bool IsValid { get; }
        public string? ErrorMessage { get; }
        
        private ValidationResult(bool isValid, string? errorMessage = null)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }
        
        public static ValidationResult Success() => new(true);
        public static ValidationResult Failure(string errorMessage) => new(false, errorMessage);
    }
}
```

### Step 3: Image Loader Implementation

```csharp
// DrawTideApp.Core/Services/ImageLoader.cs
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Core.Services
{
    public interface IImageLoader
    {
        Task<ProcessedImage> LoadImageAsync(string filePath);
        Task<ProcessedImage> LoadImageAsync(byte[] imageData);
        ProcessedImage LoadImage(string filePath);
        ProcessedImage LoadImage(byte[] imageData);
    }
    
    public class ImageLoader : IImageLoader
    {
        private readonly IImageValidator _validator;
        private readonly IDrawTideLogger _logger;
        
        public ImageLoader(IImageValidator? validator = null, IDrawTideLogger? logger = null)
        {
            _validator = validator ?? new ImageValidator();
            _logger = logger ?? new ConsoleLogger();
        }
        
        public async Task<ProcessedImage> LoadImageAsync(string filePath)
        {
            return await Task.Run(() => LoadImage(filePath));
        }
        
        public async Task<ProcessedImage> LoadImageAsync(byte[] imageData)
        {
            return await Task.Run(() => LoadImage(imageData));
        }
        
        public ProcessedImage LoadImage(string filePath)
        {
            _logger.LogInfo($"Loading image from: {filePath}");
            
            var validation = _validator.ValidateImageFile(filePath);
            if (!validation.IsValid)
                throw new ArgumentException(validation.ErrorMessage);
                
            try
            {
                var imageData = File.ReadAllBytes(filePath);
                return LoadImage(imageData);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to load image from file: {filePath}", ex);
                throw new ImageProcessingException($"Cannot load image: {ex.Message}", ex);
            }
        }
        
        public ProcessedImage LoadImage(byte[] imageData)
        {
            var validation = _validator.ValidateImageData(imageData);
            if (!validation.IsValid)
                throw new ArgumentException(validation.ErrorMessage);
                
            try
            {
                var image = Image.Load<Rgba32>(imageData);
                var processedImage = new ProcessedImage(image);
                
                // Extract metadata
                if (image.Metadata.TryGetJpegMetadata(out var jpegMetadata))
                {
                    processedImage.Metadata.OriginalFormat = "JPEG";
                    processedImage.Metadata.OriginalQuality = jpegMetadata.Quality;
                }
                
                processedImage.Metadata.ProcessedAt = DateTime.UtcNow;
                
                _logger.LogInfo($"Successfully loaded image: {image.Width}x{image.Height}");
                return processedImage;
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to load image from byte array", ex);
                throw new ImageProcessingException($"Cannot load image: {ex.Message}", ex);
            }
        }
    }
}
```

### Step 4: Image Saver Implementation

```csharp
// DrawTideApp.Core/Services/ImageSaver.cs
using SixLabors.ImageSharp.Formats.Jpeg;

namespace DrawTideApp.Core.Services
{
    public interface IImageSaver
    {
        Task<byte[]> SaveImageAsync(ProcessedImage image, int quality = 85);
        Task SaveImageAsync(ProcessedImage image, string outputPath, int quality = 85);
        byte[] SaveImage(ProcessedImage image, int quality = 85);
        void SaveImage(ProcessedImage image, string outputPath, int quality = 85);
    }
    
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
                    Quality = quality,
                    Subsample = JpegSubsample.Ratio420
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
}
```

### Step 5: Exception Handling

```csharp
// DrawTideApp.Core/Exceptions/ImageProcessingException.cs
namespace DrawTideApp.Core.Exceptions
{
    public class ImageProcessingException : Exception
    {
        public ImageProcessingException(string message) : base(message) { }
        public ImageProcessingException(string message, Exception innerException) : base(message, innerException) { }
    }
    
    public class ImageValidationException : ImageProcessingException
    {
        public ImageValidationException(string message) : base(message) { }
        public ImageValidationException(string message, Exception innerException) : base(message, innerException) { }
    }
}
```

### Step 6: Unit Tests

```csharp
// DrawTideApp.Tests/Services/ImageLoaderTests.cs
using DrawTideApp.Core.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace DrawTideApp.Tests.Services
{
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
            Assert.NotNull(result);
            Assert.True(result.Width > 0);
            Assert.True(result.Height > 0);
            Assert.Equal("JPEG", result.Metadata.OriginalFormat);
        }
        
        [Fact]
        public void LoadImage_InvalidFilePath_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _imageLoader.LoadImage("nonexistent.jpg"));
        }
        
        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void LoadImage_InvalidPath_ThrowsArgumentException(string path)
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _imageLoader.LoadImage(path));
        }
        
        private string CreateTestJpegImage()
        {
            var tempPath = Path.GetTempFileName();
            var newPath = Path.ChangeExtension(tempPath, ".jpg");
            
            using var image = new Image<Rgba32>(100, 100);
            image.Save(newPath);
            
            File.Delete(tempPath);
            return newPath;
        }
        
        public void Dispose()
        {
            if (File.Exists(_testImagePath))
                File.Delete(_testImagePath);
        }
    }
}
```

## Acceptance Criteria

- [ ] Successfully load JPEG images from file paths
- [ ] Successfully load JPEG images from byte arrays  
- [ ] Validate image format and size constraints
- [ ] Save processed images as JPEG with configurable quality
- [ ] Handle invalid inputs gracefully with meaningful errors
- [ ] Preserve image metadata where possible
- [ ] All unit tests pass with >90% code coverage

## Estimated Time

- **Duration**: 2-3 days
- **Effort**: 16-24 hours

## Dependencies

- Completed project setup
- ImageSharp library integration

## Risks and Mitigations

- **Risk**: ImageSharp memory usage for large images
  - *Mitigation*: Implement streaming for very large files, add memory monitoring
- **Risk**: JPEG quality loss during processing
  - *Mitigation*: Document quality settings, provide options for lossless intermediate processing

## Next Steps

- Proceed to Core ImageProcessor class (03-core-processor.md)
- Add integration tests with real image samples
