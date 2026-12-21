using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The SDK repositories the administrators give to Foundry (EP-007), through the HTTP API of a host on GitHub simulated by a
/// real Microcks (<see cref="GitHubSimulation"/>): an administrator gives a repository they created, which the « SDK » tab
/// of the API then shows to initialise; a repository without <c>workflows</c> in writing is refused naming it, as
/// ProblemDetails in the language of the request; a person who does not administer the instance neither reads nor gives one
/// (403). Foundry never asks GitHub to create a repository.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class SdkRepositoryApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Administrator = "foundry-admins";

    [Fact]
    public async Task An_administrator_gives_the_repository_they_created_and_the_SDK_tab_shows_it_to_initialise()
    {
        using var host = new SdkHost(infrastructure);
        using var client = host.CreateClient();

        var (status, given) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));
        var (read, tab) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/portal/apis/acme-payments/sdk-repositories"));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (status, read));
        const string Expected = """{"repositories":[{"api":"acme-payments","language":"csharp","forge":"github","repository":"payments-team/acme-payments-sdk-dotnet","state":"toInitialize"}]}""";
        Assert.Equal(Expected, given.GetRawText());
        Assert.Equal(Expected, tab.GetRawText());
    }

    [Fact]
    public async Task A_repository_without_workflows_in_writing_is_refused_naming_the_right_missing()
    {
        using var host = new SdkHost(infrastructure);
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-java" });
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd("fr");

        var (status, refusal) = await Proposals.SendAsync(client, request);
        var (_, kept) = await Get(client, "/api/admin/sdk-repositories", Administrator);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkRepositoryRightMissing"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("Droit manquant pour l'application Foundry : workflows: write", refusal.GetProperty("detail").GetString());
        Assert.Equal("""{"repositories":[]}""", kept.GetRawText());
    }

    [Fact]
    public async Task A_repository_given_to_another_API_is_refused_naming_the_API_it_serves()
    {
        using var host = new SdkHost(infrastructure);
        using var client = host.CreateClient();
        await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-orders/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));

        Assert.Equal((HttpStatusCode.Conflict, "SdkRepositoryAlreadyGiven"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["payments-team/acme-payments-sdk-dotnet", "acme-payments", ".NET"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
        Assert.Equal("""{"repositories":[]}""", (await Get(client, "/api/portal/apis/acme-orders/sdk-repositories", Proposals.TeamSpace)).Body.GetRawText());
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("GET")]
    public async Task A_person_who_does_not_administer_the_instance_neither_gives_nor_reads_the_SDK_repositories(string method)
    {
        using var host = new SdkHost(infrastructure);
        using var client = host.CreateClient();
        var route = method == "PUT" ? "/api/admin/sdk-repositories/acme-payments/csharp" : "/api/admin/sdk-repositories";

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(new HttpMethod(method), route, "payments-team",
            method == "PUT" ? new { repository = "payments-team/acme-payments-sdk-dotnet" } : null));

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("""{"repositories":[]}""", (await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace)).Body.GetRawText());
    }

    [Theory]
    [InlineData("python", "{\"repository\":\"payments-team/acme-payments-sdk-dotnet\"}", "ClientLanguageNotAvailable")]
    [InlineData("csharp", "{\"forge\":\"gitlab\",\"repository\":\"payments-team/acme-payments-sdk-dotnet\"}", "RepositoryLocationInvalid")]
    [InlineData("csharp", "{\"repository\":\"acme-payments-sdk-dotnet\"}", "RepositoryLocationInvalid")]
    public async Task A_language_not_delivered_or_a_repository_that_is_none_is_refused(string language, string body, string reason)
    {
        using var host = new SdkHost(infrastructure);
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/" + language, Administrator);
        request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        var (status, refusal) = await Proposals.SendAsync(client, request);

        Assert.Equal((HttpStatusCode.BadRequest, reason), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task Without_a_GitHub_App_no_SDK_repository_is_read()
    {
        using var host = new FoundryHost();
        using var client = host.CreateClient();

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkRepositoryForgeNotServed"), (status, Proposals.Refusal(refusal)));
    }

    private static Task<(HttpStatusCode Status, JsonElement Body)> Get(HttpClient client, string route, string groups) =>
        Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, route, groups));

    /// <summary>The host on the simulated GitHub, as the GitHub App the simulation knows, with a decisions folder of its own.</summary>
    private sealed class SdkHost(SharedInfrastructure infrastructure) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
        };
    }
}
