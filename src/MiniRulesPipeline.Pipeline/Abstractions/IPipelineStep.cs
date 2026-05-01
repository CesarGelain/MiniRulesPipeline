namespace MiniRulesPipeline.Pipeline.Abstractions;

public interface IPipelineStep<TIn, TOut>
{
    string StepName => GetType().Name;

    Task<TOut> ExecuteAsync(TIn input, CancellationToken cancellationToken = default);
}
