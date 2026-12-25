// Underwriting: the Multirisk Pro orchestrator of arazzo-insurance-demo, simplified for walkthrough 1.3 of the compose
// sample. Its HTTP traces, bodies and correlation header included, go straight to API Foundry's OTLP receiver
// (OTEL_EXPORTER_OTLP_ENDPOINT and OTEL_EXPORTER_OTLP_HEADERS in compose.yaml); its service name, underwriting-cases,
// binds them to the contract "Underwriting cases" (contracts/underwriting-cases-1.0.0.yaml).
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenTelemetry.Trace;
using Underwriting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Cases>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter());

var app = builder.Build();
app.UseMiddleware<ExchangeCapture>();
app.MapCaseEndpoints();
app.Run();
