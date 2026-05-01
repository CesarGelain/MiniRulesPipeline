using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Pipeline.Abstractions;
using MiniRulesPipeline.Pipeline.Execution;

namespace MiniRulesPipeline.Pipeline.Builder;

public sealed class PipelineBuilder<TIn, TOut>
    where TIn : TOut
    where TOut : class
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly List<Func<object, CancellationToken, Task<(object Result, string StepName, string Notes)>>> _steps = new();

    public PipelineBuilder(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
    }

    public PipelineBuilder<TIn, TOut> AddStep<TStep>(TStep step)
        where TStep : IPipelineStep<TOut, TOut>
    {
        _steps.Add(async (input, ct) =>
        {
            var typed = (TOut)input;
            var result = await step.ExecuteAsync(typed, ct);
            return (result.Context!, step.StepName, result.Notes);
        });

        return this;
    }

    public IPipeline<TIn, TOut> Build()
        => new ComposedPipeline<TIn, TOut>(_steps, _loggerFactory);
}
