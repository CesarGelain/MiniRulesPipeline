using System.Collections.Concurrent;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.ValueObjects;

namespace MiniRulesPipeline.Domain.Context;

public sealed class VehicleContext
{
    public VehicleEstimate Estimate { get; }

    public List<string> NormalizedLineDescriptions { get; set; } = new();

    public ConcurrentBag<Calibration> MatchedCalibrations { get; } = new();

    public List<Calibration> FinalCalibrations { get; set; } = new();

    public List<TraceEntry> Trace { get; } = new();

    public VehicleContext(VehicleEstimate estimate)
    {
        Estimate = estimate ?? throw new ArgumentNullException(nameof(estimate));
    }
}
