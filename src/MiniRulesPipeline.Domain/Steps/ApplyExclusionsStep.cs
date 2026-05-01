using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Repositories;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Domain.Steps;

public sealed class ApplyExclusionsStep : IPipelineStep<VehicleContext, VehicleContext>
{
    private readonly ICalibrationRuleRepository _ruleRepository;
    private readonly ILogger<ApplyExclusionsStep> _logger;

    public ApplyExclusionsStep(ICalibrationRuleRepository ruleRepository, ILogger<ApplyExclusionsStep> logger)
    {
        _ruleRepository = ruleRepository;
        _logger = logger;
    }

    public string StepName => nameof(ApplyExclusionsStep);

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

        var rules = _ruleRepository.GetAll();
        var matchedNames = input.MatchedCalibrations.Select(c => c.RuleName).ToHashSet();

        var toExclude = rules
            .Where(r => matchedNames.Contains(r.Name))
            .SelectMany(r => r.Excludes)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var before = input.MatchedCalibrations.Count;

        input.FinalCalibrations = input.MatchedCalibrations
            .Where(c => !toExclude.Contains(c.RuleName))
            .ToList();

        var excluded = before - input.FinalCalibrations.Count;
        var notes = $"{excluded} calibrations excluded";

        _logger.LogInformation("{Notes}", notes);

        return Task.FromResult(new StepExecutionResult<VehicleContext>(input, notes));
    }
}
