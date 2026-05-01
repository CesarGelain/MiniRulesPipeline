using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Steps;
using MiniRulesPipeline.Domain.ValueObjects;

namespace MiniRulesPipeline.Tests.Steps;

public sealed class BuildReportStepTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsSameContext_WithReportBuiltNotes()
    {
        var step = new BuildReportStep(NullLogger<BuildReportStep>.Instance);

        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("Replace camera", "RPL")
        ]);

        var context = new VehicleContext(estimate);
        context.FinalCalibrations.Add(new Calibration("Front Camera Calibration", "Camera", "Replace camera"));

        var result = await step.ExecuteAsync(context);

        result.Notes.Should().Be("report built");
        result.Context.FinalCalibrations.Should().HaveCount(1);
    }
}
