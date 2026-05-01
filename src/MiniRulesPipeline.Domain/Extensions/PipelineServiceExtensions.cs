using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Steps;
using MiniRulesPipeline.Pipeline.Abstractions;
using MiniRulesPipeline.Pipeline.Builder;

namespace MiniRulesPipeline.Domain.Extensions;

// Placed in Domain (not Pipeline) to avoid circular dependency:
// Domain → Pipeline is valid; Pipeline → Domain would be circular.
public static class PipelineServiceExtensions
{
    public static IServiceCollection AddVehiclePipeline(this IServiceCollection services)
    {
        services.AddTransient<IPipeline<VehicleContext, VehicleContext>>(sp =>
        {
            var loggerFactory = sp.GetRequiredService<ILoggerFactory>();

            return new PipelineBuilder<VehicleContext, VehicleContext>(loggerFactory)
                .AddStep(sp.GetRequiredService<NormalizeInputStep>())
                .AddStep(sp.GetRequiredService<MatchRulesStep>())
                .AddStep(sp.GetRequiredService<ApplyExclusionsStep>())
                .AddStep(sp.GetRequiredService<BuildReportStep>())
                .Build();
        });

        return services;
    }
}
