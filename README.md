# DrawTideApp

A specialized C# library for processing hand-drawn images in JPEG format, focusing on line smoothing algorithms for black and white drawings.

## Features

- **JPEG Input Processing**: Native support for JPEG image format
- **Monochrome Optimization**: Specialized algorithms for black and white drawings  
- **Line Smoothing**: Advanced smoothing techniques preserving artistic integrity
- **Batch Processing**: Efficient processing of multiple images
- **Configurable Parameters**: Adjustable smoothing intensity and filtering options
- **Memory Efficient**: Optimized for processing large images with minimal memory footprint

## Quick Start

```csharp
using DrawTideApp.Core;

// Basic usage
var processor = new ImageProcessor();
var result = processor.ProcessImage("input.jpg");

if (result.Success)
{
    File.WriteAllBytes("output.jpg", result.ProcessedImageData);
}

// Advanced configuration
var options = new ProcessingOptions
{
    Intensity = SmoothingIntensity.Heavy,
    OutputQuality = 95,
    NoiseReduction = NoiseReductionLevel.Medium
};

var result = await processor.ProcessImageAsync("sketch.jpg", options);
```

## Installation

```bash
dotnet add package DrawTideApp.Core
```

## Requirements

- .NET 8.0 or later
- Windows, macOS, or Linux

## Documentation

See the [Specs](Specs/) folder for detailed documentation and the [spec-implementations](spec-implementations/) folder for implementation guides.

## Building from Source

```bash
git clone https://github.com/drawtide/DrawTideApp.git
cd DrawTideApp
dotnet restore
dotnet build
dotnet test
```

## Contributing

Please read our [implementation plan](spec-implementations/README.md) for details on our development process and how to contribute.

## License

This project is licensed under the MIT License - see the LICENSE file for details.
