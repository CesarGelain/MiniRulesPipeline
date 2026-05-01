namespace MiniRulesPipeline.Pipeline.Abstractions;

public sealed class PipelineResult<T>
{
    public T Output { get; }
    public IReadOnlyList<TraceRecord> Trace { get; }
    public bool IsSuccess => FailedStep is null;
    public string? FailedStep { get; }
    public Exception? Exception { get; }

    private PipelineResult(T output, IReadOnlyList<TraceRecord> trace)
    {
        Output = output;
        Trace = trace;
    }

    private PipelineResult(T output, IReadOnlyList<TraceRecord> trace, string failedStep, Exception exception)
    {
        Output = output;
        Trace = trace;
        FailedStep = failedStep;
        Exception = exception;
    }

    public static PipelineResult<T> Success(T output, IReadOnlyList<TraceRecord> trace)
        => new(output, trace);

    public static PipelineResult<T> Failure(T output, IReadOnlyList<TraceRecord> trace, string failedStep, Exception ex)
        => new(output, trace, failedStep, ex);
}
