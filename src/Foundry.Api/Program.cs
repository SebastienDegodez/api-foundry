using Foundry.Api;
using Foundry.Api.Traffic;

var builder = WebApplication.CreateSlimBuilder(args);
builder.ListenOnFoundryPorts();
builder.Services.AddFoundryProbes();
builder.Services.AddFoundryTraffic(builder.Configuration);
builder.Services.AddFoundryHttpApi(builder.Configuration);

var app = builder.Build();
app.MapFoundryProbes();
app.MapFoundryHttpApi();
await app.RunAsync();

/// <summary>Entry point, visible to the host tests.</summary>
public partial class Program;
