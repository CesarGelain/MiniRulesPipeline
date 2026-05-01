namespace MiniRulesPipeline.Domain.ValueObjects;

public sealed record TraceEntry(string StepName, long DurationMs, string Notes);
