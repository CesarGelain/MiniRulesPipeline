using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Infrastructure;
using MiniRulesPipeline.Domain.Repositories;
using MiniRulesPipeline.Domain.Steps;

namespace MiniRulesPipeline.Domain.Extensions;

public static class DomainServiceExtensions
{
    public static IServiceCollection AddDomainServices(
        this IServiceCollection services,
        string rulesFilePath)
    {
        services.AddSingleton<ICalibrationRuleRepository>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<JsonCalibrationRuleRepository>>();
            return new JsonCalibrationRuleRepository(rulesFilePath, logger);
        });

        services.AddTransient<NormalizeInputStep>();
        services.AddTransient<MatchRulesStep>();
        services.AddTransient<ApplyExclusionsStep>();
        services.AddTransient<BuildReportStep>();
        services.AddTransient<FilterWindshieldOnlyStep>();

        return services;
    }
}
