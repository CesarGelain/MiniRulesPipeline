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

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss";
});

var app = builder.Build();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program { }
