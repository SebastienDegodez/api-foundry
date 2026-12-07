// Greenhouse: a small plant-care API whose HTTP traces, bodies included, go to an OpenTelemetry Collector.
// Its service name comes from OTEL_SERVICE_NAME (compose.yaml). Its reference contract (contracts/greenhouse-api-1.0.yaml) lags behind it on purpose: API Foundry finds the gaps.
using Greenhouse;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Plants>();
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter());

var app = builder.Build();
app.UseMiddleware<BodyCapture>();
app.MapPlantEndpoints();
app.Run();
