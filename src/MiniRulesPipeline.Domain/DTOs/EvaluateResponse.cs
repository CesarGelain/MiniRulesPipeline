namespace MiniRulesPipeline.Domain.DTOs;

public sealed record EvaluateResponse(
    string Vin,
    List<CalibrationDto> RequiredCalibrations,
    List<TraceEntryDto> Trace);

public sealed record CalibrationDto(string RuleName, string Category, string Trigger);

public sealed record TraceEntryDto(string Step, long DurationMs, string Notes);
