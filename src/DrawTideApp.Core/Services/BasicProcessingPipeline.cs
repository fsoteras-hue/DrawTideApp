using DrawTideApp.Core.Interfaces;
using DrawTideApp.Core.Models;
using DrawTideApp.Core.Exceptions;

namespace DrawTideApp.Core.Services;

/// <summary>
/// Basic processing pipeline implementation
/// </summary>
public class BasicProcessingPipeline : IProcessingPipeline
{
    private readonly IReadOnlyList<IProcessingStep> _steps;
    private readonly IDrawTideLogger _logger;

    public BasicProcessingPipeline(IEnumerable<IProcessingStep> steps, IDrawTideLogger? logger = null)
    {
        _steps = steps.ToList().AsReadOnly();
        _logger = logger ?? new ConsoleLogger();
    }

    public async Task<ProcessedImage> ExecuteAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default)
    {
        _logger.LogInfo($"Starting processing pipeline with {_steps.Count} steps");

        var current = input;
        var stepNumber = 1;

        foreach (var step in _steps.Where(s => s.IsApplicable(options)))
        {
            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogDebug($"Executing step {stepNumber}: {step.Name}");

            try
            {
                var previous = current;
                current = await step.ProcessAsync(current, options, cancellationToken);

                // Dispose previous image if it's not the original input
                if (previous != input && previous != current)
                    previous.Dispose();

                stepNumber++;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Step {step.Name} failed", ex);
                throw new ImageProcessingException($"Processing step '{step.Name}' failed: {ex.Message}", ex);
            }
        }

        _logger.LogInfo("Processing pipeline completed successfully");
        return current;
    }

    public ProcessedImage Execute(ProcessedImage input, ProcessingOptions options)
    {
        return ExecuteAsync(input, options).GetAwaiter().GetResult();
    }
}

/// <summary>
/// Placeholder processing step for Phase 1 - simply passes through the image unchanged
/// </summary>
public class PlaceholderProcessingStep : IProcessingStep
{
    public string Name => "Placeholder";

    public Task<ProcessedImage> ProcessAsync(ProcessedImage input, ProcessingOptions options, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(input);
    }

    public ProcessedImage Process(ProcessedImage input, ProcessingOptions options)
    {
        return input;
    }

    public bool IsApplicable(ProcessingOptions options)
    {
        return true; // Always applicable for testing
    }
}
