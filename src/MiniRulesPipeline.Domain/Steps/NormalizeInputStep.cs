using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Domain.Steps;

public sealed class NormalizeInputStep : IPipelineStep<VehicleContext, VehicleContext>
{
    private readonly ILogger<NormalizeInputStep> _logger;

    public NormalizeInputStep(ILogger<NormalizeInputStep> logger) => _logger = logger;

    public string StepName => nameof(NormalizeInputStep);

    public Task<StepExecutionResult<VehicleContext>> ExecuteAsync(
        VehicleContext input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["StepName"] = StepName,
            ["Vin"] = input.Estimate.Vin.Value,
            ["CorrelationId"] = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N")
        });

        var original = input.Estimate.Lines;
        var normalized = original
            .Select(l => new EstimateLine(l.Description.Trim(), l.Operation.Trim().ToUpperInvariant()))
            .DistinctBy(l => (l.Description, l.Operation))
            .ToList();

        input.NormalizedLineDescriptions = normalized.Select(l => l.Description).ToList();

        var removedCount = original.Count - normalized.Count;
        var notes = $"{normalized.Count} lines normalized" +
                    (removedCount > 0 ? $", {removedCount} duplicates removed" : string.Empty);

        _logger.LogInformation("{Notes}", notes);

        return Task.FromResult(new StepExecutionResult<VehicleContext>(input, notes));
    }
}
