using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Entities;
using MiniRulesPipeline.Domain.Steps;
using MiniRulesPipeline.Domain.ValueObjects;
using MiniRulesPipeline.Tests.Integration;

namespace MiniRulesPipeline.Tests.Steps;

public sealed class ApplyExclusionsStepTests
{
    [Fact]
    public async Task ExecuteAsync_ExcludesWindshieldCalibration_WhenBumperMatched()
    {
        var rules = new List<CalibrationRule>
        {
            new("Windshield Calibration", "Windshield", ["windshield"], []),
            new("Bumper Sensor Calibration", "Bumper", ["front bumper"], ["Windshield Calibration"])
        };

        var repo = new InMemoryCalibrationRuleRepository(rules);
        var step = new ApplyExclusionsStep(repo, NullLogger<ApplyExclusionsStep>.Instance);

        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("R&I windshield", "RI"),
            new EstimateLine("Replace front bumper", "RPL"),
            new EstimateLine("Replace airbag module", "RPL")
        ]);

        var context = new VehicleContext(estimate);
        context.MatchedCalibrations.Add(new Calibration("Windshield Calibration", "Windshield", "R&I windshield"));
        context.MatchedCalibrations.Add(new Calibration("Bumper Sensor Calibration", "Bumper", "Replace front bumper"));

        var result = await step.ExecuteAsync(context);

        result.Context.FinalCalibrations
            .Select(c => c.RuleName)
            .Should().NotContain("Windshield Calibration");

        result.Context.FinalCalibrations
            .Select(c => c.RuleName)
            .Should().Contain("Bumper Sensor Calibration");
    }
}
