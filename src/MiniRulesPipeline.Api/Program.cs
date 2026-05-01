using MiniRulesPipeline.Api.Filters;
using MiniRulesPipeline.Domain.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.Filters.Add<PipelineExceptionFilter>();
});

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();

var rulesFilePath = Path.Combine(AppContext.BaseDirectory, "rules.json");
builder.Services.AddDomainServices(rulesFilePath);
builder.Services.AddVehiclePipeline();
builder.Services.AddAutoGlassPipeline();

// structured JSON logging with scopes and per-namespace filters
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "O";
    options.JsonWriterOptions = new System.Text.Json.JsonWriterOptions { Indented = false };
});
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Logging.AddFilter("MiniRulesPipeline", LogLevel.Debug);

var app = builder.Build();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program { }
