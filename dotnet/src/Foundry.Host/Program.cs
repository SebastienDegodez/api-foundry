using Foundry.Host;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddFoundryProbes();

var app = builder.Build();
app.MapFoundryProbes();
app.Run();

/// <summary>Entry point, visible to the host tests.</summary>
public partial class Program;
