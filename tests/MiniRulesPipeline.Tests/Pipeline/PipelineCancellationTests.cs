using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Steps;
using MiniRulesPipeline.Pipeline.Abstractions;
using MiniRulesPipeline.Pipeline.Builder;
using MiniRulesPipeline.Tests.Integration;

namespace MiniRulesPipeline.Tests.Pipeline;

public sealed class PipelineCancellationTests
{
    [Fact]
    public async Task Pipeline_WhenCancelledMidExecution_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();

        var repo = new InMemoryCalibrationRuleRepository(CustomWebApplicationFactory.DefaultRules());
        var loggerFactory = NullLoggerFactory.Instance;

        var normalizeStep = new NormalizeInputStep(NullLogger<NormalizeInputStep>.Instance);
        var cancellingStep = new CancellingStepStub(cts);
        var exclusionsStep = new ApplyExclusionsStep(repo, NullLogger<ApplyExclusionsStep>.Instance);
        var buildStep = new BuildReportStep(NullLogger<BuildReportStep>.Instance);

        var pipeline = new PipelineBuilder<VehicleContext, VehicleContext>(loggerFactory)
            .AddStep(normalizeStep)
            .AddStep(cancellingStep)    // cancels here
            .AddStep(exclusionsStep)    // must not be reached
            .AddStep(buildStep)         // must not be reached
            .Build();

        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [],
        [
            new EstimateLine("Replace camera", "RPL")
        ]);

        var context = new VehicleContext(estimate);

        var act = async () => await pipeline.ExecuteAsync(context, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>(
            because: "pipeline should propagate cancellation and stop processing");
    }
}

file sealed class CancellingStepStub : IPipelineStep<VehicleContext, VehicleContext>
{
    private readonly CancellationTokenSource _cts;

    public CancellingStepStub(CancellationTokenSource cts) => _cts = cts;

    public string StepName => "CancellingStepStub";

    public Task<StepExecutionResult<VehicleContext>> ExecuteAsync(
        VehicleContext input, CancellationToken cancellationToken = default)
    {
        _cts.Cancel();
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new StepExecutionResult<VehicleContext>(input, "should not reach"));
    }
}
