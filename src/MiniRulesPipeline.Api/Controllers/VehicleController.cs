using Microsoft.AspNetCore.Mvc;
using MiniRulesPipeline.Domain.Aggregates.VehicleEstimate;
using MiniRulesPipeline.Domain.Context;
using MiniRulesPipeline.Domain.DTOs;
using MiniRulesPipeline.Pipeline.Abstractions;

namespace MiniRulesPipeline.Api.Controllers;

[ApiController]
[Route("vehicle")]
public sealed class VehicleController : ControllerBase
{
    private readonly IPipeline<VehicleContext, VehicleContext> _pipeline;
    private readonly ILogger<VehicleController> _logger;

    public VehicleController(
        IPipeline<VehicleContext, VehicleContext> pipeline,
        ILogger<VehicleController> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    [HttpPost("evaluate")]
    [ProducesResponseType(typeof(EvaluateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Evaluate(
        [FromBody] EvaluateRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryBuildEstimate(request, out var estimate, out var error))
            return BadRequest(error);

        _logger.LogInformation("Evaluating estimate for VIN {Vin}", estimate!.Vin.Value);

        return await RunPipeline(_pipeline, estimate, cancellationToken);
    }

    // AutoGlass endpoint — same validation/mapping, windshield-only pipeline via keyed DI
    [HttpPost("evaluate/autoglass")]
    [ProducesResponseType(typeof(EvaluateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EvaluateAutoGlass(
        [FromBody] EvaluateRequest request,
        [FromKeyedServices("autoglass")] IPipeline<VehicleContext, VehicleContext> autoGlassPipeline,
        CancellationToken cancellationToken)
    {
        if (!TryBuildEstimate(request, out var estimate, out var error))
            return BadRequest(error);

        _logger.LogInformation("AutoGlass evaluation for VIN {Vin}", estimate!.Vin.Value);

        return await RunPipeline(autoGlassPipeline, estimate, cancellationToken);
    }

    private bool TryBuildEstimate(
        EvaluateRequest request,
        out VehicleEstimate? estimate,
        out ProblemDetails? error)
    {
        estimate = null;
        error = null;

        if (string.IsNullOrWhiteSpace(request.Vin))
        {
            error = MakeProblem("VIN is required.");
            return false;
        }

        if (request.Lines is null || request.Lines.Count == 0)
        {
            error = MakeProblem("At least one line is required.");
            return false;
        }

        if (request.Lines.Any(l => string.IsNullOrWhiteSpace(l.Description) || string.IsNullOrWhiteSpace(l.Operation)))
        {
            error = MakeProblem("All lines must have Description and Operation.");
            return false;
        }

        try
        {
            var lines = request.Lines
                .Select(l => new EstimateLine(l.Description!, l.Operation!))
                .ToList();

            estimate = VehicleEstimate.Create(request.Vin!, request.Headers ?? [], lines);
            return true;
        }
        catch (ArgumentException ex)
        {
            error = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid request data.",
                Detail = ex.Message,
                Instance = HttpContext.Request.Path
            };
            return false;
        }
    }

    private async Task<IActionResult> RunPipeline(
        IPipeline<VehicleContext, VehicleContext> pipeline,
        VehicleEstimate estimate,
        CancellationToken cancellationToken)
    {
        var context = new VehicleContext(estimate);
        var result = await pipeline.ExecuteAsync(context, cancellationToken);

        if (!result.IsSuccess)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = $"Pipeline failed at step '{result.FailedStep}'.",
                Detail = result.Exception?.Message,
                Instance = HttpContext.Request.Path
            });
        }

        return Ok(MapToResponse(result));
    }

    private static EvaluateResponse MapToResponse(PipelineResult<VehicleContext> result)
    {
        var ctx = result.Output;

        var calibrations = ctx.FinalCalibrations
            .Select(c => new CalibrationDto(c.RuleName, c.Category, c.Trigger))
            .ToList();

        var trace = result.Trace
            .Select(t => new TraceEntryDto(t.StepName, t.DurationMs, t.Notes))
            .ToList();

        return new EvaluateResponse(ctx.Estimate.Vin.Value, calibrations, trace);
    }

    private ProblemDetails MakeProblem(string detail) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Title = "Invalid request.",
        Detail = detail,
        Instance = HttpContext.Request.Path
    };
}
