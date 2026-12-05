using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// Declares, in a real Microcks, the importer job of an API already imported (API ownership rule): <c>POST /api/jobs</c>
/// with its repository URL and the service it imported, as Microcks records an importer once it ran. Microcks never
/// fetches the URL when a job is created, and the shared container switches its scheduled refresh off, so the tests need
/// no network, and Foundry reads the job exactly as Microcks serves it (<c>GET /api/jobs</c>). Ported from
/// MicrocksImporters.java.
/// </summary>
internal sealed class MicrocksImporters(Uri microcks)
{
    private static readonly HttpClient Http = new();

    /// <summary>The main artifact of this API is imported from this repository URL, by an active importer.</summary>
    public async Task DeclareAsync(string repositoryUrl, string service, string version, bool active = true, bool mainArtifact = true, CancellationToken cancellation = default)
    {
        using var services = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/services?page=0&size=200"), cancellation));
        var id = services.RootElement.EnumerateArray()
            .First(node => node.GetProperty("name").GetString() == service && node.GetProperty("version").GetString() == version)
            .GetProperty("id").GetString();
        var job = new JsonObject
        {
            ["name"] = service + " " + version + " importer",
            ["repositoryUrl"] = repositoryUrl,
            ["mainArtifact"] = mainArtifact,
            ["active"] = active,
            ["serviceRefs"] = new JsonArray(new JsonObject { ["serviceId"] = id, ["name"] = service, ["version"] = version }),
        };
        await CreateAsync(job, cancellation);
    }

    /// <summary>Creates an active importer of this repository URL that never ran: no service named, no import date, no error.</summary>
    public Task CreateAsync(string repositoryUrl, string name, CancellationToken cancellation = default) =>
        CreateAsync(new JsonObject { ["name"] = name, ["repositoryUrl"] = repositoryUrl, ["mainArtifact"] = true, ["active"] = true }, cancellation);

    /// <summary>The importer of this repository URL, as Microcks serves it.</summary>
    public async Task<JsonElement> JobAsync(string repositoryUrl, CancellationToken cancellation = default)
    {
        using var jobs = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/jobs?page=0&size=200"), cancellation));
        return jobs.RootElement.EnumerateArray().First(job => job.GetProperty("repositoryUrl").GetString() == repositoryUrl).Clone();
    }

    /// <summary>Runs again the importer of this repository URL (<c>PUT /api/jobs/{id}/start</c>), as Microcks' scheduled refresh does.</summary>
    public Task ImportAgainAsync(string repositoryUrl, CancellationToken cancellation = default) => ActAsync(repositoryUrl, "start", cancellation);

    /// <summary>Switches off the importer of this repository URL (<c>PUT /api/jobs/{id}/stop</c>).</summary>
    public Task SwitchOffAsync(string repositoryUrl, CancellationToken cancellation = default) => ActAsync(repositoryUrl, "stop", cancellation);

    private async Task CreateAsync(JsonObject job, CancellationToken cancellation)
    {
        using var content = new StringContent(job.ToJsonString(), Encoding.UTF8, "application/json");
        using var created = await Http.PostAsync(new Uri(microcks, "api/jobs"), content, cancellation);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    private async Task ActAsync(string repositoryUrl, string action, CancellationToken cancellation)
    {
        using var jobs = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/jobs?page=0&size=200"), cancellation));
        var id = jobs.RootElement.EnumerateArray()
            .First(job => job.GetProperty("repositoryUrl").GetString() == repositoryUrl)
            .GetProperty("id").GetString();
        using var done = await Http.PutAsync(new Uri(microcks, $"api/jobs/{id}/{action}"), content: null, cancellation);
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
    }
}
