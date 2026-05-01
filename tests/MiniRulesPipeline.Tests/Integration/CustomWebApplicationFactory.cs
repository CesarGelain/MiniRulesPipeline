using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MiniRulesPipeline.Domain.Entities;
using MiniRulesPipeline.Domain.Repositories;

namespace MiniRulesPipeline.Tests.Integration;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public IReadOnlyList<CalibrationRule> Rules { get; set; } = DefaultRules();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(ICalibrationRuleRepository));

            if (descriptor is not null)
                services.Remove(descriptor);

            services.AddSingleton<ICalibrationRuleRepository>(
                new InMemoryCalibrationRuleRepository(Rules));
        });
    }

    public static IReadOnlyList<CalibrationRule> DefaultRules() =>
    [
        new CalibrationRule("Front Camera Calibration", "Camera",
            ["front camera", "windshield camera", "lane camera"], []),
        new CalibrationRule("Front Radar Calibration", "Radar",
            ["front radar", "acc radar", "adaptive cruise"], []),
        new CalibrationRule("Windshield Calibration", "Windshield",
            ["windshield", "front glass"], []),
        new CalibrationRule("Bumper Sensor Calibration", "Bumper",
            ["front bumper", "rear bumper"], ["Windshield Calibration"])
    ];
}

public sealed class InMemoryCalibrationRuleRepository : ICalibrationRuleRepository
{
    private readonly IReadOnlyList<CalibrationRule> _rules;

    public InMemoryCalibrationRuleRepository(IReadOnlyList<CalibrationRule> rules)
        => _rules = rules;

    public IReadOnlyList<CalibrationRule> GetAll() => _rules;
}
