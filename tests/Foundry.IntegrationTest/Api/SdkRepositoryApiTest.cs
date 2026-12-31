using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The SDK repositories the administrators give to Foundry (EP-007), through the HTTP API of a host on GitHub simulated by a
/// real Microcks (<see cref="GitHubSimulation"/>), and on Azure DevOps simulated likewise: an administrator gives a repository they created, which the « SDK » tab
/// of the API then shows to initialise; a repository without <c>workflows</c> in writing is refused naming it, as
/// ProblemDetails in the language of the request; a person who does not administer the instance neither reads nor gives one
/// (403). Foundry never asks GitHub to create a repository. The owner team of the API is offered its initialisation, which
/// opens one pull request and links it while it is open; another team calling the route directly is refused (403).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class SdkRepositoryApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Administrator = "foundry-admins";
    private const string Initialisation = "/api/portal/apis/acme-payments/sdk-repositories/csharp/initialisation";

    [Fact]
    public async Task An_administrator_gives_the_repository_they_created_and_the_SDK_tab_shows_it_to_initialise()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, given) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));
        var (read, tab) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/portal/apis/acme-payments/sdk-repositories"));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (status, read));
        const string Expected = """{"repositories":[{"api":"acme-payments","language":"csharp","forge":"github","repository":"payments-team/acme-payments-sdk-dotnet","state":"toInitialize","address":null,"pullRequest":null,"contract":null,"regeneration":null,"initializable":false}]}""";
        Assert.Equal(Expected, given.GetRawText());
        Assert.Equal(Expected.Replace("\"address\":null", "\"address\":\"https://github.com/payments-team/acme-payments-sdk-dotnet\"", StringComparison.Ordinal)
            .Replace("\"initializable\":false", "\"initializable\":true", StringComparison.Ordinal), tab.GetRawText());
    }

    [Fact]
    public async Task A_repository_without_workflows_in_writing_is_refused_naming_the_right_missing()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-java" });
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd("fr");

        var (status, refusal) = await Proposals.SendAsync(client, request);
        var (_, kept) = await Get(client, "/api/admin/sdk-repositories", Administrator);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkRepositoryRightMissing"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("Droit manquant pour l'application Foundry : workflows: write", refusal.GetProperty("detail").GetString());
        Assert.Equal($$"""{"repositories":[],"page":{{ContractApiTest.FirstPage(0)}}}""", kept.GetRawText());
    }

    // AC-01 on Azure Repos
    [Fact]
    public async Task An_administrator_gives_a_repository_of_Azure_Repos_and_the_SDK_tab_shows_it_to_initialise()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, given) = await Proposals.SendAsync(client, AzureRepository("acme-payments-sdk-dotnet"));
        var (_, tab) = await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace);

        Assert.Equal(HttpStatusCode.OK, status);
        const string Expected = """{"repositories":[{"api":"acme-payments","language":"csharp","forge":"azure-devops","repository":"contoso/Payments/acme-payments-sdk-dotnet","state":"toInitialize","address":null,"pullRequest":null,"contract":null,"regeneration":null,"initializable":false}]}""";
        Assert.Equal(Expected, given.GetRawText());
        Assert.Equal(Expected.Replace("\"address\":null", "\"address\":\"https://dev.azure.com/contoso/Payments/_git/acme-payments-sdk-dotnet\"", StringComparison.Ordinal)
            .Replace("\"initializable\":false", "\"initializable\":true", StringComparison.Ordinal), tab.GetRawText());
    }

    // AC-03
    [Fact]
    public async Task A_repository_of_Azure_Repos_Foundry_may_not_write_is_refused_naming_the_right_and_nothing_is_kept()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        var request = AzureRepository("acme-payments-sdk-read-only");
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd("fr");

        var (status, refusal) = await Proposals.SendAsync(client, request);
        var (_, kept) = await Get(client, "/api/admin/sdk-repositories", Administrator);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkRepositoryRightMissing"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("Droit manquant pour l'application Foundry : écrire le code (Contribute et Create branch)", refusal.GetProperty("detail").GetString());
        Assert.Equal($$"""{"repositories":[],"page":{{ContractApiTest.FirstPage(0)}}}""", kept.GetRawText());
    }

    [Fact]
    public async Task A_repository_of_Azure_Repos_the_identity_does_not_see_is_refused_in_its_own_words()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, refusal) = await Proposals.SendAsync(client, AzureRepository("unknown-api"));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkRepositoryNotVisible"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_repository_of_Azure_Repos_written_by_its_id_is_recorded_by_its_name_and_serves_no_second_API()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, given) = await Proposals.SendAsync(client, AzureRepository("79500000-0000-4000-8000-000000000001"));
        var (second, refusal) = await Proposals.SendAsync(client, AzureRepository("ACME-payments-sdk-dotnet", "acme-orders"));

        Assert.Equal((HttpStatusCode.OK, "contoso/Payments/acme-payments-sdk-dotnet"), (status, given.GetProperty("repositories")[0].GetProperty("repository").GetString()));
        Assert.Equal((HttpStatusCode.Conflict, "SdkRepositoryAlreadyGiven"), (second, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_repository_of_Azure_Repos_is_refused_for_Python_in_its_own_words()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/python", Administrator, new { forge = "azure-devops", repository = "contoso/Payments/acme-payments-sdk-python" });
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd("fr");

        var (status, refusal) = await Proposals.SendAsync(client, request);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkLanguageNotOnForge", "Foundry ne tient pas encore de dépôt SDK Python sur Azure DevOps : donnez un dépôt GitHub"),
            (status, Proposals.Refusal(refusal), refusal.GetProperty("detail").GetString()));
    }

    [Theory]
    [InlineData("https://tfs.acme.example/tfs", null, "Foundry ne lit pas de dépôt SDK sur Azure DevOps Server", "SdkRepositoryForgeNotServed")]
    [InlineData(null, AzureDevOpsSimulation.ExpiredToken, "Azure DevOps refuse le jeton de Foundry : il a expiré, a été révoqué, ou n'a pas la portée qui lit le code. Remplacez le jeton de l'instance, puis recommencez", "SdkForgeTokenRefused")]
    public async Task An_Azure_DevOps_Server_or_a_token_expired_is_refused_in_its_own_words(string? url, string? token, string message, string reason)
    {
        using var host = new SdkHost(infrastructure, azureDevOps: url, azureToken: token);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        var request = AzureRepository("acme-payments-sdk-dotnet");
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd("fr");

        var (status, refusal) = await Proposals.SendAsync(client, request);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, reason, message), (status, Proposals.Refusal(refusal), refusal.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task A_name_with_a_space_is_refused_with_the_characters_Foundry_takes()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { forge = "azure-devops", repository = "contoso/Acme Payments/acme-sdk" }));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("a name with a space or an accent is not taken", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_repository_given_to_another_API_is_refused_naming_the_API_it_serves()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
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
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        var route = method == "PUT" ? "/api/admin/sdk-repositories/acme-payments/csharp" : "/api/admin/sdk-repositories";

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(new HttpMethod(method), route, "payments-team",
            method == "PUT" ? new { repository = "payments-team/acme-payments-sdk-dotnet" } : null));

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("""{"repositories":[]}""", (await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace)).Body.GetRawText());
    }

    [Theory]
    [InlineData("go", "{\"repository\":\"payments-team/acme-payments-sdk-dotnet\"}", "ClientLanguageNotAvailable")]
    [InlineData("csharp", "{\"forge\":\"gitlab\",\"repository\":\"payments-team/acme-payments-sdk-dotnet\"}", "RepositoryLocationInvalid")]
    [InlineData("csharp", "{\"repository\":\"acme-payments-sdk-dotnet\"}", "RepositoryLocationInvalid")]
    public async Task A_language_not_delivered_or_a_repository_that_is_none_is_refused(string language, string body, string reason)
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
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
        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(SdkHost.CatalogueOf("2.3.0"), TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "SdkRepositoryForgeNotServed"), (status, Proposals.Refusal(refusal)));
    }

    // The code of an SDK is reviewed by a person: an agent of the owner team opens none, nor does it learn anything else.
    [Fact]
    public async Task An_agent_of_the_owner_team_does_not_initialise_the_repository()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Post, "/api/portal/apis/acme-payments/sdk-repositories/csharp/initialisation");
        request.Headers.Add(TestIdentity.AgentSpaceHeader, Proposals.TeamSpace);

        var (status, refusal) = await Proposals.SendAsync(client, request);

        Assert.Equal((HttpStatusCode.Forbidden, "ReviewNeedsAPerson"), (status, Proposals.Refusal(refusal)));
    }

    // AC-05: only the owner team is offered the initialisation; another team calling the route directly is refused (403).
    [Fact]
    public async Task Only_the_owner_team_is_offered_the_initialisation_and_another_team_is_refused_without_a_pull_request()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-dotnet" }));

        var (_, owner) = await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace);
        var (_, other) = await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", "checkout-team");
        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, Initialisation, "checkout-team"));

        Assert.True(owner.GetProperty("repositories")[0].GetProperty("initializable").GetBoolean());
        Assert.False(other.GetProperty("repositories")[0].GetProperty("initializable").GetBoolean());
        Assert.Equal((HttpStatusCode.Forbidden, "SdkInitialisationReservedToOwnerTeam"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["acme-payments"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
        Assert.Equal("toInitialize", (await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace)).Body
            .GetProperty("repositories")[0].GetProperty("state").GetString());
    }

    // AC-01 end to end: the Kiota of the PATH writes the client of the contract Microcks holds, beside the model, and the
    // simulated GitHub takes the tree only with the real client, its lock file pointed at contract/acme-payments.yaml, the
    // contract aimed at its mock and the manifest; the answer then links the pull request it opened.
    [Fact]
    public async Task The_owner_team_initialises_the_repository_with_the_client_Kiota_writes_and_the_tab_links_the_pull_request()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = new SdkHost(infrastructure, infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        await host.SeedAsync(token);
        using var client = host.CreateClient();
        var (given, _) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-e2e" }));

        var (status, initialised) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, Initialisation));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (given, status));
        Assert.Equal("""{"repositories":[{"api":"acme-payments","language":"csharp","forge":"github","repository":"payments-team/acme-payments-sdk-e2e","state":"initializing","address":"https://github.com/payments-team/acme-payments-sdk-e2e","pullRequest":"https://github.com/payments-team/acme-payments-sdk-e2e/pull/1","contract":null,"regeneration":null,"initializable":false}]}""",
            initialised.GetRawText());
    }

    // AC-03: the tab links the pull request open from foundry/init-sdk-dotnet; a second click opens none.
    [Fact]
    public async Task While_the_pull_request_of_the_initialisation_is_open_the_tab_links_it_and_a_second_click_opens_none()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", Administrator,
            new { repository = "payments-team/acme-payments-sdk-empty" }));

        var (status, initialised) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, Initialisation));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""{"repositories":[{"api":"acme-payments","language":"csharp","forge":"github","repository":"payments-team/acme-payments-sdk-empty","state":"initializing","address":"https://github.com/payments-team/acme-payments-sdk-empty","pullRequest":"https://github.com/payments-team/acme-payments-sdk-empty/pull/1","contract":null,"regeneration":null,"initializable":false}]}""",
            initialised.GetRawText());
    }

    // EP-007-S06 AC-01, AC-02: the manifest on 2.3.0 on the default branch, the pull request #7 of the regeneration on 2.4.0.
    [Theory]
    [InlineData("2.3.0", """"state":"upToDate","address":"https://github.com/payments-team/acme-payments-sdk-filled","pullRequest":null,"contract":"2.3.0","regeneration":null"""")]
    [InlineData("2.4.0", """"state":"regenerationInReview","address":"https://github.com/payments-team/acme-payments-sdk-filled","pullRequest":"https://github.com/payments-team/acme-payments-sdk-filled/pull/7","contract":"2.3.0","regeneration":"2.4.0"""")]
    public async Task The_tab_tells_whether_the_SDK_is_up_to_date_with_the_contract_in_force(string inForce, string expected)
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken, inForce);
        await host.GiveAsync("payments-team/acme-payments-sdk-filled", TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, tab) = await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(expected, tab.GetRawText(), StringComparison.Ordinal);
    }

    // The same three answers on Azure Repos, whose pipeline regenerates the client too: up to date, in review with its link, expected before.
    [Theory]
    [InlineData("acme-payments-sdk-filled", "2.3.0", "upToDate", null, null)]
    [InlineData("acme-payments-sdk-filled", "2.4.0", "regenerationInReview", "/pullrequest/8", "2.4.0")]
    [InlineData("acme-payments-sdk-behind", "2.4.0", "regenerationExpected", null, "2.4.0")]
    public async Task The_tab_tells_whether_the_SDK_of_Azure_Repos_is_up_to_date(string repository, string inForce, string state, string? pullRequest, string? regeneration)
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken, inForce);
        await host.GiveAsync("contoso/Payments/" + repository, TestContext.Current.CancellationToken, Forge.AzureDevOps);
        using var client = host.CreateClient();

        var (status, tab) = await Get(client, "/api/portal/apis/acme-payments/sdk-repositories", Proposals.TeamSpace);

        Assert.Equal(HttpStatusCode.OK, status);
        var told = tab.GetProperty("repositories")[0];
        var address = "https://dev.azure.com/contoso/Payments/_git/" + repository;
        Assert.Equal((state, address, pullRequest is null ? null : address + pullRequest, "2.3.0", regeneration),
            (told.GetProperty("state").GetString(), told.GetProperty("address").GetString(), told.GetProperty("pullRequest").GetString(),
                told.GetProperty("contract").GetString(), told.GetProperty("regeneration").GetString()));
    }

    [Fact]
    public async Task An_API_without_an_SDK_repository_in_the_language_is_refused_naming_it()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, Initialisation));

        Assert.Equal((HttpStatusCode.NotFound, "SdkRepositoryNotGiven"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["acme-payments", ".NET"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    // A client is generated in Go, an SDK repository is not.
    [Fact]
    public async Task No_SDK_repository_is_initialised_in_a_language_Foundry_holds_none_in()
    {
        using var host = new SdkHost(infrastructure);
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, Initialisation.Replace("/csharp/", "/go/", StringComparison.Ordinal)));

        Assert.Equal((HttpStatusCode.BadRequest, "ClientLanguageNotAvailable"), (status, Proposals.Refusal(refusal)));
    }

    private static HttpRequestMessage AzureRepository(string repository, string api = "acme-payments") => Proposals.Request(HttpMethod.Put, "/api/admin/sdk-repositories/" + api + "/csharp", Administrator,
        new { forge = "azure-devops", repository = "contoso/Payments/" + repository });

    private static Task<(HttpStatusCode Status, JsonElement Body)> Get(HttpClient client, string route, string groups) =>
        Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, route, groups));

    /// <summary>
    /// The host on the simulated GitHub, as the GitHub App the simulation knows, and on the simulated Azure DevOps, with a decisions folder of its own, which may
    /// hold the catalogue of a last pass: acme-payments 2.3.0, owned by payments-team, and acme-orders.
    /// </summary>
    private sealed class SdkHost(SharedInfrastructure infrastructure, string? microcks = null, string? azureDevOps = null, string? azureToken = null) : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-sdk-repositories-");

        /// <summary>An SDK repository given and initialised already, which no request gives.</summary>
        public Task GiveAsync(string repository, CancellationToken cancellationToken, Forge? forge = null) =>
            new FileSdkRepositories(decisions.FullName).RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
                new SdkRepository(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp), new RepositoryName(forge ?? Forge.GitHub, repository)), cancellationToken);

        public Task SeedAsync(CancellationToken cancellationToken, string version = "2.3.0") =>
            new FileCatalogueStore(decisions.FullName).WriteAsync(CatalogueOf(version), cancellationToken);

        internal static InternalCatalogue CatalogueOf(string version) => InternalCatalogue.Of(
            [
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", version), ApiProtocol.Rest),
                    new ApiImport(ApiOwner.Of([new TeamSpaceId(Proposals.TeamSpace)]), new ImportDate(null))),
                new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-orders", "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(), new ImportDate(null))),
            ], new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero));

        protected override IReadOnlyDictionary<string, string> Settings => microcks is null ? Base : new Dictionary<string, string>(Base) { ["foundry.microcks.url"] = microcks };

        private Dictionary<string, string> Base => new()
        {
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
            ["foundry.github.url"] = GitHubSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.azure-devops.url"] = azureDevOps ?? AzureDevOpsSimulation.Simulation.Url(infrastructure).ToString(),
            ["foundry.azure-devops.token-path"] = AzureDevOpsSimulation.TokenFile(azureToken ?? AzureDevOpsSimulation.WriteToken),
            ["foundry.decisions.directory"] = decisions.FullName,
            // No pass of the catalogue: the one seeded is the one read.
            ["foundry.catalogue.projection-interval"] = "PT0S",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }
    }
}
