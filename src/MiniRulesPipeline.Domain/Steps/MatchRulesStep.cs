using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Repositories;
using MiniRulesPipeline.Domain.ValueObjects;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Domain.Steps;

public sealed class MatchRulesStep : IPipelineStep<VehicleContext, VehicleContext>
{
    private const string BumperRuleName = "Bumper Sensor Calibration";

    private readonly ICalibrationRuleRepository _ruleRepository;
    private readonly ILogger<MatchRulesStep> _logger;

    public MatchRulesStep(ICalibrationRuleRepository ruleRepository, ILogger<MatchRulesStep> logger)
    {
        _ruleRepository = ruleRepository;
        _logger = logger;
    }

    public string StepName => nameof(MatchRulesStep);

    public async Task<StepExecutionResult<VehicleContext>> ExecuteAsync(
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
        var headers = input.Estimate.Headers;
        var lineDescriptions = input.NormalizedLineDescriptions;

        var matchTasks = rules.Select(rule => Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (rule.Name == BumperRuleName && !input.Estimate.HasAirbagOperation)
            {
                _logger.LogDebug("Skipping {RuleName}: no airbag operation in estimate", rule.Name);
                return;
            }

            if (!rule.Matches(headers, lineDescriptions))
                return;

            var trigger = rule.FindTrigger(headers, lineDescriptions) ?? string.Empty;
            input.MatchedCalibrations.Add(new Calibration(rule.Name, rule.Category, trigger));

            _logger.LogDebug("Rule matched: {RuleName} triggered by '{Trigger}'", rule.Name, trigger);

        }, cancellationToken));

        await Task.WhenAll(matchTasks);

        var notes = $"{input.MatchedCalibrations.Count} matches across {rules.Count} rules";
        _logger.LogInformation("{Notes}", notes);

        return new StepExecutionResult<VehicleContext>(input, notes);
    }
}
