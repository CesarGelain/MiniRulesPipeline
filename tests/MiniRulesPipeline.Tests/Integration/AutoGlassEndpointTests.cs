using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MiniRulesPipeline.Domain.DTOs;

namespace MiniRulesPipeline.Tests.Integration;

public sealed class AutoGlassEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AutoGlassEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task EvaluateAutoGlass_ReturnsOnlyWindshieldCalibrations()
    {
        var request = new EvaluateRequest(
            Vin: "1HGCM82633A123456",
            Headers: [],
            Lines:
            [
                new EstimateLineRequest("Replace front camera", "RPL"),
                new EstimateLineRequest("R&I windshield", "RI"),
                new EstimateLineRequest("Calibrate front radar", "CAL")
            ]);

        var response = await _client.PostAsJsonAsync("/vehicle/evaluate/autoglass", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<EvaluateResponse>();
        body.Should().NotBeNull();

        body!.RequiredCalibrations.Should().OnlyContain(
            c => c.Category == "Windshield",
            because: "AutoGlass pipeline filters to Windshield category only");

        body.Trace.Select(t => t.Step).Should().ContainInOrder(
            "NormalizeInputStep", "MatchRulesStep", "FilterWindshieldOnlyStep");
    }

    [Fact]
    public async Task EvaluateAutoGlass_WithNoWindshieldMatch_ReturnsEmptyCalibrations()
    {
        var request = new EvaluateRequest(
            Vin: "1HGCM82633A123456",
            Headers: [],
            Lines: [new EstimateLineRequest("Calibrate front radar", "CAL")]);

        var response = await _client.PostAsJsonAsync("/vehicle/evaluate/autoglass", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<EvaluateResponse>();
        body!.RequiredCalibrations.Should().BeEmpty(
            because: "no windshield-related lines were in the estimate");
    }
}
