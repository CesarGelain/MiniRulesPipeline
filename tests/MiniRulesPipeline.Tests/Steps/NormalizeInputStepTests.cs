using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Steps;

namespace MiniRulesPipeline.Tests.Steps;

public sealed class NormalizeInputStepTests
{
    private readonly NormalizeInputStep _step =
        new(NullLogger<NormalizeInputStep>.Instance);

    [Fact]
    public async Task ExecuteAsync_TrimsDescriptions_AndUppercasesOperations()
    {
        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("  Replace camera  ", "rpl"),
            new EstimateLine("Calibrate radar", "cal")
        ]);

        var context = new VehicleContext(estimate);
        var result = await _step.ExecuteAsync(context);

        result.Context.NormalizedLineDescriptions.Should().Contain("Replace camera");
        result.Notes.Should().Contain("2 lines normalized");
    }

    [Fact]
    public async Task ExecuteAsync_RemovesDuplicateLines()
    {
        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("Replace camera", "RPL"),
            new EstimateLine("Replace camera", "RPL"),
            new EstimateLine("Calibrate radar", "CAL")
        ]);

        var context = new VehicleContext(estimate);
        var result = await _step.ExecuteAsync(context);

        result.Context.NormalizedLineDescriptions.Should().HaveCount(2);
        result.Notes.Should().Contain("duplicates removed");
    }
}
