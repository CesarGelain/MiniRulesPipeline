namespace MiniRulesPipeline.Domain.ValueObjects;

public sealed record Vin
{
    public string Value { get; }

    private Vin(string value) => Value = value;

    public static Vin Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new ArgumentException("VIN cannot be null or empty.", nameof(raw));

        var normalized = raw.Trim().ToUpperInvariant();

        if (normalized.Length < 11 || normalized.Length > 17)
            throw new ArgumentException($"VIN '{raw}' has invalid length.", nameof(raw));

        return new Vin(normalized);
    }

    public override string ToString() => Value;
}
