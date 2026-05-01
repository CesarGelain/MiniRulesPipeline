using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Steps;
using MiniRulesPipeline.Tests.Integration;

namespace MiniRulesPipeline.Tests.Steps;

public sealed class MatchRulesStepTests
{
    private readonly MatchRulesStep _step;

    public MatchRulesStepTests()
    {
        var repo = new InMemoryCalibrationRuleRepository(CustomWebApplicationFactory.DefaultRules());
        _step = new MatchRulesStep(repo, NullLogger<MatchRulesStep>.Instance);
    }

    [Fact]
    public async Task ExecuteAsync_CaseInsensitiveSubstringMatch_FindsRule()
    {
        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("REPLACE FRONT CAMERA", "RPL")
        ]);

        var context = new VehicleContext(estimate);
        context.NormalizedLineDescriptions.Add("REPLACE FRONT CAMERA");

        var result = await _step.ExecuteAsync(context);

        result.Context.MatchedCalibrations
            .Select(c => c.RuleName)
            .Should().Contain("Front Camera Calibration");
    }

    [Fact]
    public async Task ExecuteAsync_MatchesFromHeaders_WhenLineDoesNotMatch()
    {
        var estimate = VehicleEstimate.Create("1HGCM82633A123456",
            headers: ["Front Radar"],
            lines: [new EstimateLine("Unrelated operation", "RPL")]);

        var context = new VehicleContext(estimate);
        context.NormalizedLineDescriptions.Add("Unrelated operation");

        var result = await _step.ExecuteAsync(context);

        result.Context.MatchedCalibrations
            .Select(c => c.RuleName)
            .Should().Contain("Front Radar Calibration");
    }

    [Fact]
    public async Task ExecuteAsync_BumperRule_NotMatchedWithoutAirbag()
    {
        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("Replace front bumper", "RPL")
        ]);

        var context = new VehicleContext(estimate);
        context.NormalizedLineDescriptions.Add("Replace front bumper");

        var result = await _step.ExecuteAsync(context);

        result.Context.MatchedCalibrations
            .Select(c => c.RuleName)
            .Should().NotContain("Bumper Sensor Calibration");
    }
}
