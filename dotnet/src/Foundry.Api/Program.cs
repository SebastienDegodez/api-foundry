using Foundry.Api;
using Foundry.Api.Traffic;

var builder = WebApplication.CreateSlimBuilder(args);
// Same port as the Java host, which the Helm chart probes; ASPNETCORE_URLS or --urls still win.
if (string.IsNullOrEmpty(builder.Configuration[WebHostDefaults.ServerUrlsKey]) && string.IsNullOrEmpty(builder.Configuration["HTTP_PORTS"]))
{
    builder.WebHost.UseUrls("http://0.0.0.0:8080");
}
builder.Services.AddFoundryProbes();
builder.Services.AddFoundryTraffic(builder.Configuration);

var app = builder.Build();
app.MapFoundryProbes();
app.Run();

/// <summary>Entry point, visible to the host tests.</summary>
public partial class Program;
