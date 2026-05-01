using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Domain.Steps;

public sealed class BuildReportStep : IPipelineStep<VehicleContext, VehicleContext>
{
    private readonly ILogger<BuildReportStep> _logger;

    public BuildReportStep(ILogger<BuildReportStep> logger) => _logger = logger;

    public string StepName => nameof(BuildReportStep);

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

        var notes = "report built";
        _logger.LogInformation("{Notes} — {Count} calibrations", notes, input.FinalCalibrations.Count);

        return Task.FromResult(new StepExecutionResult<VehicleContext>(input, notes));
    }
}
