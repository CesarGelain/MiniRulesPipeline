using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MiniRulesPipeline.Domain.DTOs;

namespace MiniRulesPipeline.Tests.Integration;

public sealed class VehicleEvaluateEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public VehicleEvaluateEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Evaluate_WithValidEstimate_Returns200WithExpectedCalibrations()
    {
        var request = new EvaluateRequest(
            Vin: "1HGCM82633A123456",
            Headers: ["Front Bumper", "Windshield", "Front Radar"],
            Lines:
            [
                new EstimateLineRequest("Replace front camera", "RPL"),
                new EstimateLineRequest("Calibrate front radar", "CAL"),
                new EstimateLineRequest("R&I windshield", "RI"),
                new EstimateLineRequest("Replace front bumper", "RPL")
            ]);

        var response = await _client.PostAsJsonAsync("/vehicle/evaluate", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<EvaluateResponse>();
        body.Should().NotBeNull();
        body!.Vin.Should().Be("1HGCM82633A123456");

        var ruleNames = body.RequiredCalibrations.Select(c => c.RuleName).ToList();
        ruleNames.Should().Contain("Front Camera Calibration");
        ruleNames.Should().Contain("Front Radar Calibration");
        ruleNames.Should().Contain("Windshield Calibration");
        ruleNames.Should().NotContain("Bumper Sensor Calibration");

        body.Trace.Should().HaveCount(4);
        body.Trace.Select(t => t.Step).Should().ContainInOrder(
            "NormalizeInputStep", "MatchRulesStep", "ApplyExclusionsStep", "BuildReportStep");
    }

    [Fact]
    public async Task Evaluate_WithMissingVin_Returns400ProblemDetails()
    {
        var request = new EvaluateRequest(
            Vin: null,
            Headers: [],
            Lines: [new EstimateLineRequest("Replace camera", "RPL")]);

        var response = await _client.PostAsJsonAsync("/vehicle/evaluate", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Evaluate_WithEmptyLines_Returns400ProblemDetails()
    {
        var request = new EvaluateRequest(
            Vin: "1HGCM82633A123456",
            Headers: [],
            Lines: []);

        var response = await _client.PostAsJsonAsync("/vehicle/evaluate", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Evaluate_WithAirbagLine_IncludesBumperSensorCalibration()
    {
        var request = new EvaluateRequest(
            Vin: "1HGCM82633A123456",
            Headers: [],
            Lines:
            [
                new EstimateLineRequest("Replace front bumper", "RPL"),
                new EstimateLineRequest("Replace airbag module", "RPL")
            ]);

        var response = await _client.PostAsJsonAsync("/vehicle/evaluate", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<EvaluateResponse>();
        body!.RequiredCalibrations
            .Select(c => c.RuleName)
            .Should().Contain("Bumper Sensor Calibration");
    }
}
