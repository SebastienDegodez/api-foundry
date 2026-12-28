using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Api;

/// <summary>The contract in force of an API over HTTP: the text Microcks (<see cref="LocalAnswers"/>) holds, unchanged, as a file.</summary>
public sealed class ContractDownloadApiTest : IDisposable
{
    private const string Text = "openapi: 3.0.3 # été\nservers:\n  - url: https://factures.acme.internal\n";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-contract-download-");
    private readonly LocalAnswers microcks = new(target => target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) => (200, """[{"id":"s1","name":"api-facture","version":"1.0.0","type":"REST"}]"""),
        "/api/resources/service/s1" => (200, JsonSerializer.Serialize(new object[] { new { name = "api-facture-1.0.0.yaml", type = "OPEN_API_SPEC", mainArtifact = true, content = Text } })),
        _ when target.StartsWith("/api/keycloak", StringComparison.Ordinal) => (200, """{"enabled":false}"""),
        _ => (200, "[]"),
    });

    public void Dispose()
    {
        microcks.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task The_contract_is_a_file_named_after_its_API_and_nobody_reads_it_signed_out()
    {
        await using var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string> { ["foundry.microcks.url"] = microcks.Address });
        await replica.SeedAsync();
        using var client = replica.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, "/api/portal/apis/api-facture/contract", "paiements", null);

        using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
        using var signedOut = await client.GetAsync(new Uri("/api/portal/apis/api-facture/contract", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Unauthorized), (answer.StatusCode, signedOut.StatusCode));
        Assert.Equal(("application/yaml; charset=utf-8", "attachment; filename=\"api-facture-1.0.0.yaml\""),
            (answer.Content.Headers.ContentType?.ToString(), answer.Content.Headers.ContentDisposition?.ToString()));
        Assert.Equal(Text, await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
