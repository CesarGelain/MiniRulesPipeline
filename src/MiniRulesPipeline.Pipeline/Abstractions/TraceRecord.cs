namespace MiniRulesPipeline.Pipeline.Abstractions;

public sealed record TraceRecord(string StepName, long DurationMs, string Notes, bool Failed = false);
