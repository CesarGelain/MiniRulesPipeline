# Mini Rules Pipeline

.NET 8 API that evaluates vehicle repair estimates and determines, via a composable pipeline, which ADAS calibrations are required.

## How To Run

### Prerequisites
- .NET 8 SDK

### Execute API

```bash
dotnet run --project src/MiniRulesPipeline.Api
```

### Request example

```bash
curl -X POST http://localhost:5063/vehicle/evaluate \
  -H "Content-Type: application/json" \
  -d '{
    "vin": "1HGCM82633A123456",
    "headers": ["Front Bumper", "Windshield", "Front Radar"],
    "lines": [
      { "description": "Replace front camera", "operation": "RPL" },
      { "description": "Calibrate front radar",  "operation": "CAL" },
      { "description": "R&I windshield",         "operation": "RI"  },
      { "description": "Replace front bumper",   "operation": "RPL" }
    ]
  }'
```

### Run tests

```bash
dotnet test
# with verbosity enabled to see each test
dotnet test --verbosity normal
```

---

## Architecture

### Domain-Driven Design

The application follows Domain-Driven Design (DDD) with separation into three projects:

- **MiniRulesPipeline.Pipeline**: abstractions (`IPipelineStep`, `IPipeline`, `PipelineBuilder`). No domain dependencies — it can be reused in other contexts.
- **MiniRulesPipeline.Domain**: core business — Aggregates (`VehicleEstimate`), Value Objects (`Vin`, `Calibration`), Entities (`CalibrationRule`), Steps, Repository interface and JSON.
- **MiniRulesPipeline.Api**: HTTP boundary — Controller, Global Filter, DI wiring.

![layers](./docs/images/layers.png)

### Pipeline flow

```
Request → VehicleController
            ↓ (validação no boundary)
         VehicleEstimate.Create()  ← Aggregate Root ensures invariants
            ↓
         VehicleContext            ← mutable state that flows through the pipeline
            ↓
         NormalizeInputStep        → trim, uppercase, dedup
            ↓
         MatchRulesStep            → parallel execution via Task.WhenAll
            ↓
         ApplyExclusionsStep       → removes calibrations according to excludes
            ↓
         BuildReportStep           → semantically closes the pipeline
            ↓
         PipelineResult<VehicleContext>
            ↓
         VehicleController → EvaluateResponse (presentation DTO)
```

---

## Design decisions

### ConcurrentBag vs lock on MatchRulesStep

The `MatchRulesStep` processes rules in parallel via `Task.WhenAll`. To accumulate
matches in a thread-safe way without explicit locks, I chose `ConcurrentBag<Calibration>`.

**Trade-off**: `ConcurrentBag` does not guarantee order — but the order of calibrations is not a business
requirement. If it were, I would use `ConcurrentQueue` or
a `lock` around a `List`.

### StepExecutionResult wrapper

Each step returns `StepExecutionResult<TContext>` instead of `TContext` directly.
This allows the step to provide its own **notes** for the trace
without needing to know the pipeline’s tracing mechanism (avoids coupling).

Alternative considered: adding `LastStepNotes` to `VehicleContext`.
Rejected because it pollutes the domain context with infrastructure concerns.

### Boundary validation

All input validation (missing VIN, empty lines, null fields) occurs in the
`VehicleController`, before entering the pipeline. The pipeline assumes it receives
valid data — this simplifies the steps and follows the fail-fast principle
at the application boundary.

### Bumper business rule (item 4.4)

The rule “Bumper Sensor Calibration only appears if there is an airbag operation”
is implemented explicitly in the `MatchRulesStep` as a commented `if`,
and exposed as the `HasAirbagOperation` property on the `VehicleEstimate` aggregate.

I did not create a generic “conditional rules” system because this is a specific requirement, 
and a generic system would be overengineering for the current scope.

### Separate projects

It was decided to separate into three projects (Pipeline, Domain, Api) in order to:
1. Allow reuse of the Pipeline in other domains without pulling in the Domain
2. Isolate the domain from HTTP infrastructure
3. Facilitate unit testing without loading the Web API

### DI lifetimes

- `ICalibrationRuleRepository` → **Singleton**: loaded from JSON once, immutable
- Steps → **Transient**: stateless, new per request (ConcurrentBag starts empty)
- `IPipeline` → **Transient**: built on each request with injected steps

---

## Additional packages

| Package                            | Reason                                                   |
|:-----------------------------------|:---------------------------------------------------------|
| `FluentAssertions`                 | Assertions legible in tests                              |
| `NSubstitute`                      | Mocking within unit tests when necessary                 |
| `Microsoft.AspNetCore.Mvc.Testing` | WebApplicationFactory for end-to-end integration testing |

---

## Bonus implementation

### B1 — AutoGlass Pipeline (Reusing steps)

Implemented the `POST /vehicle/evaluate/autoglass` endpoint, which run as an
alternative pipeline composed of:

```
NormalizeInputStep → MatchRulesStep → FilterWindshieldOnlyStep
```

`NormalizeInputStep` and `MatchRulesStep` are **reused without modification**.
`FilterWindshieldOnlyStep` is the only new step, retaining only calibrations from the
`Windshield` category. This demonstrates the **Open/Closed Principle** in practice:
new behaviors are added through composition, not modification.

The two pipelines coexist via **Keyed Services** to .NET 8:

```csharp
// Registry
services.AddKeyedTransient<IPipeline<VehicleContext, VehicleContext>>("autoglass", ...);

// Endpoint injection
public async Task<IActionResult> EvaluateAutoGlass(
    [FromBody] EvaluateRequest request,
    [FromKeyedServices("autoglass")] IPipeline<VehicleContext, VehicleContext> pipeline,
    ...)
```

I chose Keyed Services (native to .NET 8) instead of creating a derived interface
(`IAutoGlassPipeline`) because it avoids type proliferation to solve a DI
configuration problem.

### B3 - Structured Tracing with iLogger Scopes

All steps emit structured logs with a scope containing `StepName`, `Vin` and
`CorrelationId` (extracted from `Activity.Current?.TraceId` for compatibility with 
OpenTelemetry or generated as a GUID as a fallback):

```csharp
using var scope = _logger.BeginScope(new Dictionary<string, object>
{
    ["StepName"] = StepName,
    ["Vin"] = input.Estimate.Vin.Value,
    ["CorrelationId"] = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N")
});
```

The `Program.cs` configures `AddJsonConsole` with `IncludeScopes = true` and applies
namespace-level filtering — `Microsoft.*` at `Warning`, `MiniRulesPipeline.*` at `Debug` —
to reduce noise and streamline correlation in log aggregators (Datadog, Loki, etc.).

Example of step-by-step output:

```json
{
  "Timestamp": "2026-05-01T10:06:09.8546133-03:00",
  "LogLevel": "Information",
  "Category": "MiniRulesPipeline.Domain.Steps.MatchRulesStep",
  "Message": "3 matches across 4 rules",
  "Scopes": [
    { "StepName": "MatchRulesStep", "Vin": "1HGCM82633A123456", "CorrelationId": "..." }
  ]
}
```

---

## What I Left Out and Why

- **OpenAPI/Swagger**: removed with `--no-openapi` so as not to complicate the startup; In production, I would add with `AddOpenApi()` 
and XML documentation
- **Health checks**: outside the scope of the test
- **Bônus B2 (Feature Flag)**: I opted for B1 + B3 which together demonstrate more dimensions of the architecture — pipeline 
composition and observability.
- **OpenTelemetry SDK completo**: The `CorrelationId` via `Activity.Current` it's already compatible with the OTel trace layer; 
I didn't add the full SDK because there's no collector configured in the environment.

---

## What would I do with more time

- **Outbox pattern**: publish domain events (`CalibrationRequested`) after the pipeline
- **Idempotency**: VIN caching to avoid reprocessing identical estimates
- **Regras dinâmicas**: loading `rules.json` from a configurable endpoint without restarting, using `IOptionsMonitor` + `FileSystemWatcher`
- **FluentValidation**: more expressive than manual validation in the controller

---
