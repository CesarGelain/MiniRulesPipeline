namespace MiniRulesPipeline.Pipeline.Abstractions;

public interface IPipelineStep<TIn, TOut>
{
    string StepName => GetType().Name;

    Task<StepExecutionResult<TOut>> ExecuteAsync(TIn input, CancellationToken cancellationToken = default);
}
