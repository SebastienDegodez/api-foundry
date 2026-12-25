using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The sandbox repository of the mocks of the partners (FR-604) through the HTTP API of a host on GitHub simulated by a real
/// Microcks (<see cref="GitHubSimulation"/>): an administrator declares the repository they created and reads how its workflow
/// stands; each refusal tells why, in the language of the request, and records nothing; no one else reads nor declares it.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class SandboxRepositoryApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Route = "/api/admin/sandbox-repository";
    private const string Administrator = "foundry-admins";

    [Fact]
    public async Task An_administrator_declares_the_repository_they_created_and_reads_how_its_workflow_stands()
    {
        using var host = new SandboxHost(infrastructure);
        using var client = host.CreateClient();
        var (_, none) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Route, Administrator));

        var (status, declared) = await DeclareAsync(client, new { repository = "acme-org/sandbox-ready" });
        var (_, read) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Route, Administrator));

        Assert.Equal("""{"repository":null,"unreadable":false}""", none.GetRawText());
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(declared.GetRawText(), read.GetRawText());
        var repository = read.GetProperty("repository");
        Assert.Equal(("github", "acme-org/sandbox-ready", "nadia", "toUpdate"), (Text(repository, "forge"), Text(repository, "name"), Text(repository, "by"), Text(repository, "workflow")));
        Assert.Equal("https://github.com/acme-org/sandbox/pull/9", Text(repository, "workflowPullRequest"));
        // Its check succeeded long ago and it is still open: the forge does not let Foundry merge it.
        Assert.Equal("""[{"number":1,"address":"https://github.com/acme-org/sandbox/pull/1","pending":true}]""", repository.GetProperty("mocksPullRequests").GetRawText());
    }

    [Theory]
    [InlineData(null, "acme-org/sandbox-rights", "SandboxRightMissing", "Droit manquant pour l'application Foundry sur le dépôt bac à sable : pull_requests: write, workflows: write, checks: read")]
    [InlineData(null, "acme-org/sandbox-foreign", "SandboxRepositoryNotDedicated", "ce dépôt contient autre chose que les mocks : src")]
    [InlineData(null, "payments/unknown-api", "SandboxRepositoryNotReachable", "payments/unknown-api")]
    [InlineData("azure-devops", "contoso/Payments/sandbox", "SandboxForgeNotServed", "Azure DevOps")]
    public async Task A_repository_Foundry_cannot_serve_is_refused_saying_why_and_nothing_is_recorded(string? forge, string repository, string reason, string told)
    {
        using var host = new SandboxHost(infrastructure);
        using var client = host.CreateClient();

        var (status, refusal) = await DeclareAsync(client, new { forge, repository });
        var (_, kept) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Route, Administrator));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, reason), (status, Proposals.Refusal(refusal)));
        Assert.Contains(told, refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal("""{"repository":null,"unreadable":false}""", kept.GetRawText());
    }

    [Fact]
    public async Task A_forge_that_does_not_answer_is_503_and_a_name_that_is_no_repository_400()
    {
        using var host = new SandboxHost(infrastructure, "http://127.0.0.1:9");
        using var client = host.CreateClient();

        var (unavailable, refusal) = await DeclareAsync(client, new { repository = "acme-org/sandbox-ready" });
        var (malformed, invalid) = await DeclareAsync(client, new { repository = "../sandbox" });

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "SandboxForgeUnavailable"), (unavailable, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.BadRequest, "RepositoryLocationInvalid"), (malformed, Proposals.Refusal(invalid)));
    }

    [Fact]
    public async Task No_one_but_an_administrator_reads_nor_declares_it()
    {
        using var host = new SandboxHost(infrastructure);
        using var client = host.CreateClient();

        var (read, _) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Route));
        var (declared, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, Route, json: new { repository = "acme-org/sandbox-ready" }));

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (read, declared));
        Assert.Equal("NotAnAdministrator", Proposals.Refusal(refusal));
    }

    private static string? Text(JsonElement repository, string member) => repository.GetProperty(member).GetString();

    private static Task<(HttpStatusCode Status, JsonElement Body)> DeclareAsync(HttpClient client, object repository)
    {
        var request = Proposals.Request(HttpMethod.Put, Route, Administrator, repository);
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd("fr");
        return Proposals.SendAsync(client, request);
    }

    private sealed class SandboxHost(SharedInfrastructure infrastructure, string? forge = null) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = forge ?? GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.catalogue.projection-interval"] = "PT0S",
        };
    }
}
