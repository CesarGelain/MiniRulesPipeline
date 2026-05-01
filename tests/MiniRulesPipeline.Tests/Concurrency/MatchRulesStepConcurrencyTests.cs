using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.Entities;
using MiniRulesPipeline.Domain.Steps;
using MiniRulesPipeline.Tests.Integration;

namespace MiniRulesPipeline.Tests.Concurrency;

public sealed class MatchRulesStepConcurrencyTests
{
    [Fact]
    public async Task ExecuteAsync_With50ParallelRules_DoesNotLoseMatchesOrThrow()
    {
        const int ruleCount = 50;

        var rules = Enumerable.Range(1, ruleCount)
            .Select(i => new CalibrationRule(
                name: $"Rule {i:D2}",
                category: "Test",
                matchKeywords: [$"keyword {i}"],
                excludes: []))
            .ToList();

        var repo = new InMemoryCalibrationRuleRepository(rules);
        var step = new MatchRulesStep(repo, NullLogger<MatchRulesStep>.Instance);

        var lines = Enumerable.Range(1, ruleCount)
            .Select(i => new EstimateLine($"keyword {i} operation", "RPL"))
            .ToList();

        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [], lines);

        var tasks = Enumerable.Range(0, 10).Select(async _ =>
        {
            var context = new VehicleContext(estimate);
            context.NormalizedLineDescriptions = lines.Select(l => l.Description).ToList();

            var result = await step.ExecuteAsync(context);
            return result.Context.MatchedCalibrations.Count;
        });

        var counts = await Task.WhenAll(tasks);

        counts.Should().AllSatisfy(count =>
            count.Should().Be(ruleCount,
                because: "each of the 50 rules should match exactly once per execution"));
    }

    [Fact]
    public async Task ExecuteAsync_RunConcurrentlyOnSameStep_NeverThrows()
    {
        var rules = Enumerable.Range(1, 50)
            .Select(i => new CalibrationRule($"Rule {i}", "Test", [$"sensor{i}"], []))
            .ToList();

        var repo = new InMemoryCalibrationRuleRepository(rules);
        var step = new MatchRulesStep(repo, NullLogger<MatchRulesStep>.Instance);

        var lines = rules.Select(r => new EstimateLine(r.MatchKeywords[0], "RPL")).ToList();
        var estimate = VehicleEstimate.Create("1HGCM82633A123456", [], lines);

        var act = async () =>
        {
            var concurrentTasks = Enumerable.Range(0, 20).Select(async _ =>
            {
                var ctx = new VehicleContext(estimate);
                ctx.NormalizedLineDescriptions = lines.Select(l => l.Description).ToList();
                await step.ExecuteAsync(ctx);
            });

            await Task.WhenAll(concurrentTasks);
        };

        await act.Should().NotThrowAsync(
            because: "MatchRulesStep must be thread-safe via ConcurrentBag");
    }
}
