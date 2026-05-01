using System.Text.Json;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Entities;
using MiniRulesPipeline.Domain.Repositories;

namespace MiniRulesPipeline.Domain.Infrastructure;

public sealed class JsonCalibrationRuleRepository : ICalibrationRuleRepository
{
    private readonly IReadOnlyList<CalibrationRule> _rules;

    public JsonCalibrationRuleRepository(string filePath, ILogger<JsonCalibrationRuleRepository> logger)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Rules file not found: {filePath}");

        var json = File.ReadAllText(filePath);
        var rawRules = JsonSerializer.Deserialize<List<RuleJson>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidDataException("rules.json is empty or invalid.");

        _rules = rawRules
            .Select(r => new CalibrationRule(
                r.Name ?? throw new InvalidDataException("Rule name is required"),
                r.Category ?? string.Empty,
                r.MatchKeywords ?? Enumerable.Empty<string>(),
                r.Excludes ?? Enumerable.Empty<string>()))
            .ToList()
            .AsReadOnly();

        logger.LogInformation("Loaded {RuleCount} calibration rules from {FilePath}", _rules.Count, filePath);
    }

    public IReadOnlyList<CalibrationRule> GetAll() => _rules;

    private sealed record RuleJson(
        string? Name,
        string? Category,
        List<string>? MatchKeywords,
        List<string>? Excludes);
}
