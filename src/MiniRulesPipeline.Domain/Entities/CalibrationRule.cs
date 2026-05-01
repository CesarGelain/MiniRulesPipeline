namespace MiniRulesPipeline.Domain.Entities;

public sealed class CalibrationRule
{
    public string Name { get; }
    public string Category { get; }
    public IReadOnlyList<string> MatchKeywords { get; }
    public IReadOnlyList<string> Excludes { get; }

    public CalibrationRule(
        string name,
        string category,
        IEnumerable<string> matchKeywords,
        IEnumerable<string> excludes)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Rule name cannot be empty.", nameof(name));

        Name = name;
        Category = category;
        MatchKeywords = matchKeywords.ToList().AsReadOnly();
        Excludes = excludes.ToList().AsReadOnly();
    }

    public bool Matches(IEnumerable<string> headers, IEnumerable<string> lineDescriptions)
    {
        var allTexts = headers.Concat(lineDescriptions);

        return MatchKeywords.Any(keyword =>
            allTexts.Any(text =>
                text.Contains(keyword, StringComparison.OrdinalIgnoreCase)));
    }

    public string? FindTrigger(IEnumerable<string> headers, IEnumerable<string> lineDescriptions)
    {
        var allTexts = headers.Concat(lineDescriptions).ToList();

        return allTexts.FirstOrDefault(text =>
            MatchKeywords.Any(keyword =>
                text.Contains(keyword, StringComparison.OrdinalIgnoreCase)));
    }
}
