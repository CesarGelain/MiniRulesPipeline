using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Pipeline.Execution;

internal sealed class ComposedPipeline<TIn, TOut> : IPipeline<TIn, TOut>
    where TIn : TOut
    where TOut : class
{
    private readonly IReadOnlyList<Func<object, CancellationToken, Task<(object Result, string StepName, string Notes)>>> _steps;
    private readonly ILogger<ComposedPipeline<TIn, TOut>> _logger;

    internal ComposedPipeline(
        IEnumerable<Func<object, CancellationToken, Task<(object Result, string StepName, string Notes)>>> steps,
        ILoggerFactory loggerFactory)
    {
        _steps = steps.ToList().AsReadOnly();
        _logger = loggerFactory.CreateLogger<ComposedPipeline<TIn, TOut>>();
    }

    public async Task<PipelineResult<TOut>> ExecuteAsync(TIn input, CancellationToken cancellationToken = default)
    {
        var trace = new List<TraceRecord>();
        object current = input!;

        foreach (var step in _steps)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sw = Stopwatch.StartNew();
            string stepName = "Unknown";

            try
            {
                var (result, name, notes) = await step(current, cancellationToken);
                sw.Stop();

                stepName = name;
                var record = new TraceRecord(name, sw.ElapsedMilliseconds, notes);
                trace.Add(record);

                _logger.LogInformation(
                    "Step {StepName} completed in {DurationMs}ms. Notes: {Notes}",
                    name, sw.ElapsedMilliseconds, notes);

                current = result;
            }
            catch (OperationCanceledException)
            {
                sw.Stop();
                trace.Add(new TraceRecord(stepName, sw.ElapsedMilliseconds, "Cancelled", Failed: true));
                _logger.LogWarning("Pipeline cancelled at step {StepName}", stepName);
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                trace.Add(new TraceRecord(stepName, sw.ElapsedMilliseconds, $"Failed: {ex.Message}", Failed: true));
                _logger.LogError(ex, "Pipeline failed at step {StepName}", stepName);

                return PipelineResult<TOut>.Failure(
                    (TOut)current,
                    trace.AsReadOnly(),
                    stepName,
                    ex);
            }
        }

        return PipelineResult<TOut>.Success((TOut)current, trace.AsReadOnly());
    }
}
