using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Domain.Steps;

public sealed class FilterWindshieldOnlyStep : IPipelineStep<VehicleContext, VehicleContext>
{
    private readonly ILogger<FilterWindshieldOnlyStep> _logger;

    public FilterWindshieldOnlyStep(ILogger<FilterWindshieldOnlyStep> logger) => _logger = logger;

    public string StepName => nameof(FilterWindshieldOnlyStep);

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

        var before = input.MatchedCalibrations.Count;

        input.FinalCalibrations = input.MatchedCalibrations
            .Where(c => c.Category.Equals("Windshield", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var filtered = before - input.FinalCalibrations.Count;
        var notes = $"{input.FinalCalibrations.Count} windshield calibrations retained, {filtered} filtered out";

        _logger.LogInformation("{Notes}", notes);

        return Task.FromResult(new StepExecutionResult<VehicleContext>(input, notes));
    }
}
