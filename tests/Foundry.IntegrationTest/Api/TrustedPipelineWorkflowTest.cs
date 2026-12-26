using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Forges;
using Microsoft.Extensions.Time.Testing;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The example of a workflow the documentation gives to the teams (EP-007): its own commands, run as GitHub Actions runs them, against Foundry on a real
/// port and a forge that signs the identity of the run.
/// </summary>
public sealed class TrustedPipelineWorkflowTest : IAsyncLifetime
{
    private static readonly string Example = Path.Combine(AppContext.BaseDirectory, "docs", "trusted-pipelines", "read-contract.yml");

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-trusted-pipeline-workflow-");
    private readonly string address = "http://127.0.0.1:" + FreePort().ToString(CultureInfo.InvariantCulture);
    private EnterpriseServer forge = null!;
    private TrustedPipelinesHost foundry = null!;

    public async ValueTask InitializeAsync()
    {
        forge = await EnterpriseServer.StartAsync(TestContext.Current.CancellationToken);
        var state = Path.Combine(folder.FullName, "state");
        foundry = new TrustedPipelinesHost(forge, new Dictionary<string, string> { ["foundry.decisions.directory"] = state },
            new FakeTimeProvider(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero)), address);
        foundry.UseKestrel(new Uri(address).Port);
        foundry.StartServer();
        await foundry.SeededAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await foundry.DisposeAsync();
        await forge.DisposeAsync();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData(null, "acme-payments")]
    [InlineData("Order API", "Order API")]
    public async Task The_workflow_of_the_documentation_reads_the_contract_once_its_repository_is_trusted(string? named, string api)
    {
        var read = Path.Combine(folder.FullName, "contract.openapi.yaml");

        var refused = await RunAsync(named);
        var kept = File.Exists(read);
        await foundry.AsAsync("ines", HttpMethod.Post, "/api/portal/apis/" + Uri.EscapeDataString(api) + "/trusted-pipelines", new { repository = EnterpriseServer.SdkRepository });
        var accepted = await RunAsync(named);

        Assert.True(refused.ExitCode == 1 && refused.Output.Contains("::error title=Read the contract::API Foundry answered 403: ", StringComparison.Ordinal), refused.Output);
        Assert.False(kept);
        Assert.True(accepted.ExitCode == 0, accepted.Output);
        Assert.Contains("title: " + api, await File.ReadAllTextAsync(read, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    /// <summary>The commands of the workflow, in order, until one fails, for the API it names or this one.</summary>
    private async Task<ProcessRun> RunAsync(string? named)
    {
        var stream = new YamlStream();
        using var reader = new StreamReader(Example);
        stream.Load(reader);
        var workflow = (YamlMappingNode)stream.Documents[0].RootNode;
        Assert.Equal("write", workflow["permissions"]["id-token"].ToString());
        var job = workflow["jobs"]["contract"];
        var api = named ?? job["env"]["API"].ToString();
        var last = new ProcessRun(0, string.Empty);
        foreach (var step in ((YamlSequenceNode)job["steps"]).TakeWhile(_ => last.ExitCode == 0))
        {
            last = await ProcessRun.Of("env",
            [
                "FOUNDRY_URL=" + address + "/", "API=" + api, "RUNNER_TEMP=" + folder.FullName, "NO_PROXY=127.0.0.1", "no_proxy=127.0.0.1",
                "ACTIONS_ID_TOKEN_REQUEST_URL=" + forge.Address + "/ci/token?api-version=2.0", "ACTIONS_ID_TOKEN_REQUEST_TOKEN=ci-request-token",
                "bash", "-e", "-c", step["run"].ToString(),
            ], folder.FullName, TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        }

        return last;
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
