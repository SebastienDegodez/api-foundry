using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// #626 AC-08: the APIMetadata file <c>foundry generate</c> writes makes each generated example reachable in the real
/// Microcks of the run. The contract Contract Quotes 1.0, the examples and the metadata the command line wrote are
/// imported, then the mock is called: each example by its own request, an unknown identifier (404 for any one, through the
/// FALLBACK and JS dispatchers) and a request without a token (401, JS). JS dispatchers need Microcks' JVM image, the one
/// of the run.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksDispatchersTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private static readonly HttpClient Http = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-dispatchers-microcks-").FullName;

    [Fact]
    public async Task Each_generated_example_answers_its_own_request_in_the_Microcks_mock()
    {
        var token = TestContext.Current.CancellationToken;
        var contract = Path.Combine(directory, "contract-quotes-1.0.yaml");
        File.Copy(TeamSpaces.Contract("contract-quotes-1.0"), contract);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of(
            "generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output,
            "--technique", "nominal", "--technique", "declared-error", "--technique", "boundary-values");
        Assert.True(run.ExitCode == 0, run.Described);
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-quotes-1.0.examples.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-quotes-1.0.metadata.yaml"));
        var mock = infrastructure.Microcks.GetRestMockEndpoint("Contract Quotes", "1.0").ToString().TrimEnd('/');

        // FALLBACK over URI_PARTS: the known identifier, its own 404 and any other identifier.
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Get($"{mock}/contracts/contractId-1"), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Get($"{mock}/contracts/unknown-contractId-404"), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Get($"{mock}/contracts/C-999"), token));

        // JS: no token first, then the known identifier, then the fallback for any other one.
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(Get($"{mock}/holders/holderId-1"), token));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(Get($"{mock}/holders/unknown-holderId-401"), token));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Authorized(Get($"{mock}/holders/holderId-1")), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Authorized(Get($"{mock}/holders/unknown-holderId-404")), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Authorized(Get($"{mock}/holders/H-999")), token));

        // JSON_BODY: each bound of the amount, and the nominal for any other amount.
        foreach (var amount in new[] { "0", "10000", "5000" })
        {
            Assert.Equal(HttpStatusCode.OK, await StatusAsync(Post($"{mock}/contracts/quotes", "{\"contractId\":\"C-001\",\"amount\":" + amount + "}"), token));
        }

        // No metadata: Microcks infers URI_PARTS for the ranks, each bound and the nominal answer.
        foreach (var rank in new[] { "1", "99" })
        {
            Assert.Equal(HttpStatusCode.OK, await StatusAsync(Get($"{mock}/ranks/{rank}"), token));
        }
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static HttpRequestMessage Get(string url) => new(HttpMethod.Get, url);

    private static HttpRequestMessage Post(string url, string body) =>
        new(HttpMethod.Post, url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpRequestMessage Authorized(HttpRequestMessage request)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "any-token");
        return request;
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpRequestMessage request, CancellationToken token)
    {
        using (request)
        {
            using var response = await Http.SendAsync(request, token);
            return response.StatusCode;
        }
    }
}
