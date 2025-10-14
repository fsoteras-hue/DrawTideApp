using DrawTideApp.Core.Models;
using DrawTideApp.Core.Services;

namespace DrawTideApp.Core.Interfaces;

/// <summary>
/// Interface for processing pipelines
/// </summary>
public interface IProcessingPipeline
{
    Task<ProcessedImage> ExecuteAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default);
    ProcessedImage Execute(ProcessedImage input, ProcessingOptions options);
}

/// <summary>
/// Interface for individual processing steps
/// </summary>
public interface IProcessingStep
{
    string Name { get; }
    Task<ProcessedImage> ProcessAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default);
    ProcessedImage Process(ProcessedImage input, ProcessingOptions options);
    bool IsApplicable(ProcessingOptions options);
}
