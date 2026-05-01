using MiniRulesPipeline.Domain.ValueObjects;

namespace MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;

public sealed class VehicleEstimate
{
    public Vin Vin { get; }
    public IReadOnlyList<string> Headers { get; }
    public IReadOnlyList<EstimateLine> Lines { get; }

    public bool HasAirbagOperation =>
        Lines.Any(l => l.Description.Contains("airbag", StringComparison.OrdinalIgnoreCase));

    private VehicleEstimate(Vin vin, IReadOnlyList<string> headers, IReadOnlyList<EstimateLine> lines)
    {
        Vin = vin;
        Headers = headers;
        Lines = lines;
    }

    public static VehicleEstimate Create(
        string rawVin,
        IEnumerable<string> headers,
        IEnumerable<EstimateLine> lines)
    {
        var vin = Vin.Create(rawVin);

        var headerList = (headers ?? Enumerable.Empty<string>())
            .Select(h => h?.Trim() ?? string.Empty)
            .Where(h => !string.IsNullOrEmpty(h))
            .ToList()
            .AsReadOnly();

        var lineList = (lines ?? Enumerable.Empty<EstimateLine>()).ToList();

        if (lineList.Count == 0)
            throw new ArgumentException("Estimate must have at least one line.", nameof(lines));

        return new VehicleEstimate(vin, headerList, lineList.AsReadOnly());
    }
}
