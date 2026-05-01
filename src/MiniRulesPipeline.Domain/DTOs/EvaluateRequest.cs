namespace MiniRulesPipeline.Domain.DTOs;

public sealed record EvaluateRequest(
    string? Vin,
    List<string>? Headers,
    List<EstimateLineRequest>? Lines);

public sealed record EstimateLineRequest(string? Description, string? Operation);
