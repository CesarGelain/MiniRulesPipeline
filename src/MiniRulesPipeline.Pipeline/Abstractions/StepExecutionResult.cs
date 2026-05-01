namespace MiniRulesPipeline.Pipeline.Abstractions;

public sealed record StepExecutionResult<T>(T Context, string Notes);
