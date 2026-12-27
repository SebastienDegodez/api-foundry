using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Forges;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The trusted pipelines (EP-007) of an API deleted from the catalogue (A2.9), through the HTTP API: the pipeline, that of the SDK included, the
/// people of the team and the administrator of the instance get what an API that does not exist answers, and all of it comes back once it is restored.
/// </summary>
public sealed class DeletedApiPipelinesTest : IAsyncLifetime
{
    private const string Payments = "acme-payments";
    private const string Unknown = "acme-unknown";
    private const string Admin = "/api/admin/trusted-pipelines";

    private static readonly object Docs = new { repository = TrustedPipelinesHost.Docs };
    private static readonly Dictionary<string, object?> SdkRun = new() { ["repository"] = EnterpriseServer.SdkRepository, ["repository_id"] = "812734", ["event_name"] = "schedule" };

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-deleted-api-pipelines-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private EnterpriseServer forge = null!;

    public async ValueTask InitializeAsync()
    {
        forge = await EnterpriseServer.StartAsync(TestContext.Current.CancellationToken);
        forge.Ids[TrustedPipelinesHost.Docs] = TrustedPipelinesHost.DocsId;
    }

    public async ValueTask DisposeAsync()
    {
        await forge.DisposeAsync();
        SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_pipeline_reads_nothing_of_a_deleted_API_on_every_replica_and_reads_it_again_once_it_is_restored(string mode)
    {
        await using var first = await AuthorisedAsync(mode);
        await using var second = Host(mode);
        var before = await second.AsPipelineAsync(HttpMethod.Get, ContractOf(Payments));

        await DecideAsync(first, HttpMethod.Post);
        var asked = forge.Tokens.Count;
        var deleted = await second.AsPipelineAsync(HttpMethod.Get, ContractOf(Payments));
        // Its forge silent, an API that does not exist is still refused, and so is this one: nothing tells it is only deleted.
        forge.Down = true;
        var silent = await second.AsPipelineAsync(HttpMethod.Get, ContractOf(Payments));
        var unknown = await second.AsPipelineAsync(HttpMethod.Get, ContractOf(Unknown));
        var never = forge.Tokens.Count;
        forge.Down = false;
        await DecideAsync(first, HttpMethod.Delete);
        var restored = await second.AsPipelineAsync(HttpMethod.Get, ContractOf(Payments));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (before.Status, unknown.Status));
        Assert.All([deleted, silent], answer => Assert.Equal((unknown.Status, unknown.Body.Replace(Unknown, Payments, StringComparison.Ordinal), unknown.Type), answer));
        Assert.Equal(before, restored);
        Assert.Equal(asked, never);
    }

    [Fact]
    public async Task The_people_read_and_decide_on_its_pipelines_as_on_those_of_an_unknown_API()
    {
        await using var host = await AuthorisedAsync("file");
        var before = (await ListsAsync(host), Every: (await host.AsAsync("thomas", HttpMethod.Get, Admin)).Body.GetRawText());

        await DecideAsync(host, HttpMethod.Post);
        foreach (var person in new[] { "ines", "karim", "thomas" })
        {
            Assert.Equal(await AnswersAsync(host, person, Unknown), await AnswersAsync(host, person, Payments));
        }

        Assert.Equal("""{"readable":true,"manageable":true,"pipelines":[],"decisions":[]}""", (await host.AsAsync("thomas", HttpMethod.Get, Admin)).Body.GetRawText());
        await DecideAsync(host, HttpMethod.Delete);

        Assert.Equal(before, (await ListsAsync(host), (await host.AsAsync("thomas", HttpMethod.Get, Admin)).Body.GetRawText()));
        Assert.Contains(TrustedPipelinesHost.Docs, before.Every, StringComparison.Ordinal);
        Assert.Contains(EnterpriseServer.SdkRepository, before.Every, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_pipeline_of_its_SDK_reads_nothing_either_until_it_is_restored()
    {
        await using var host = await AuthorisedAsync("file");
        await File.WriteAllTextAsync(Path.Combine(folder.CreateSubdirectory("decisions/.client-generation").FullName, "sdk-contracts.jsonl"),
            $$"""{"id":"{{Guid.NewGuid():N}}","api":"acme-payments","language":"csharp","version":"2.4.0","forge":"github","repository":"{{EnterpriseServer.ContractRepository}}","path":"{{EnterpriseServer.ContractPath}}","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","sdkRepository":"812734","at":"2026-12-20T09:00:00Z"}""" + "\n",
            TestContext.Current.CancellationToken);
        var before = await host.AsPipelineAsync(HttpMethod.Get, SdkContractOf(Payments), SdkRun);

        await DecideAsync(host, HttpMethod.Post);
        var deleted = await host.AsPipelineAsync(HttpMethod.Get, SdkContractOf(Payments), SdkRun);
        var unknown = await host.AsPipelineAsync(HttpMethod.Get, SdkContractOf(Unknown), SdkRun);
        await DecideAsync(host, HttpMethod.Delete);
        var restored = await host.AsPipelineAsync(HttpMethod.Get, SdkContractOf(Payments), SdkRun);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (before.Status, restored.Status));
        Assert.Equal((unknown.Status, unknown.Body.Replace(Unknown, Payments, StringComparison.Ordinal)), (deleted.Status, deleted.Body));
        Assert.Equal(HttpStatusCode.Forbidden, deleted.Status);
    }

    [Fact]
    public async Task While_nobody_can_tell_what_is_deleted_no_pipeline_reads()
    {
        await using var host = await AuthorisedAsync("file");
        await DecideAsync(host, HttpMethod.Post);
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".catalogue", "api-deletions.jsonl"), "{ torn\n", TestContext.Current.CancellationToken);

        foreach (var api in new[] { Payments, Unknown })
        {
            var (status, refusal, _) = await host.AsPipelineAsync(HttpMethod.Get, ContractOf(api));
            Assert.Equal((HttpStatusCode.ServiceUnavailable, "DeletedApisUnreadable"), (status, Proposals.Refusal(JsonDocument.Parse(refusal).RootElement)));
        }
    }

    private static string ContractOf(string api) => $"/api/portal/apis/{api}/pipeline-contract";

    private static string SdkContractOf(string api) => $"/api/portal/apis/{api}/sdk-repositories/csharp/contract";

    private static string PipelinesOf(string api) => $"/api/portal/apis/{api}/trusted-pipelines";

    private static async Task<string> ListsAsync(TrustedPipelinesHost host) =>
        (await host.AsAsync("ines", HttpMethod.Get, PipelinesOf(Payments))).Body.GetRawText() + (await host.AsAsync("karim", HttpMethod.Get, PipelinesOf(Payments))).Body.GetRawText();

    /// <summary>What this person gets on the pipelines of this API: read, added, revoked, that of the SDK included; under one same name.</summary>
    private static async Task<IReadOnlyList<string>> AnswersAsync(TrustedPipelinesHost host, string person, string api)
    {
        List<string> answers = [];
        foreach (var (method, route, body) in new[]
        {
            (HttpMethod.Get, PipelinesOf(api), null), (HttpMethod.Post, PipelinesOf(api), Docs), (HttpMethod.Delete, $"{PipelinesOf(api)}/{TrustedPipelinesHost.Docs}", null),
            (HttpMethod.Delete, $"{PipelinesOf(api)}/{EnterpriseServer.SdkRepository}", null), (HttpMethod.Get, ContractOf(api), null),
        })
        {
            var (status, answer) = await host.AsAsync(person, method, route, body);
            answers.Add($"{method} {status} {answer.GetRawText().Replace(Unknown, Payments, StringComparison.Ordinal)}");
        }

        return answers;
    }

    /// <summary>Thomas deletes acme-payments (POST), or restores it (DELETE).</summary>
    private static async Task DecideAsync(TrustedPipelinesHost host, HttpMethod method)
    {
        var (status, _) = await host.AsAsync("thomas", method, method == HttpMethod.Post ? DeletionsReplica.Route : $"{DeletionsReplica.Route}?api={Payments}", new { api = Payments });
        Assert.Equal(HttpStatusCode.OK, status);
    }

    private TrustedPipelinesHost Host(string mode) => new(forge, PersonalTokenHost.StorageIn(folder.FullName, mode), clock);

    /// <summary>An instance where Inès authorised the documentation repository for acme-payments, whose SDK repository Thomas gave.</summary>
    private async Task<TrustedPipelinesHost> AuthorisedAsync(string mode)
    {
        var host = await Host(mode).SeededAsync();
        var (status, _) = await host.AsAsync("ines", HttpMethod.Post, PipelinesOf(Payments), Docs);
        Assert.Equal(HttpStatusCode.OK, status);
        return host;
    }
}
