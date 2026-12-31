using System.Net;
using System.Text.Json;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The repositories of the team spaces through the HTTP API (A2.8), on two replicas that share their files: what an administrator
/// attaches or detaches on one holds at the next request on the other, for the owner of an API of the catalogue as for the contracts
/// a member reads; the settings of the instance keep their word; a confirmation is asked by the server, and a journal nobody can read
/// opens nothing.
/// </summary>
public sealed class SpaceRepositoriesApiTest : IAsyncLifetime
{
    private const string Administrator = "foundry-admins";
    private const string Paiements = "/api/admin/team-spaces/paiements/repositories";
    private const string Checkout = "/api/admin/team-spaces/checkout/repositories";
    private const string PaymentsApi = "acme/payments-api";

    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-space-repositories-api-");
    private Replica first = null!;
    private Replica second = null!;

    public async ValueTask InitializeAsync()
    {
        await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of([Imported("api-paiement", PaymentsApi)], DateTimeOffset.UtcNow), Token);
        (first, second) = (new Replica(decisions.FullName), new Replica(decisions.FullName));
        await Send(HttpMethod.Post, "/api/admin/team-spaces", Administrator, new { space = "paiements", name = "Équipe Paiements" });
        await Send(HttpMethod.Post, "/api/admin/team-spaces", Administrator, new { space = "checkout", name = "Checkout" });
    }

    [Fact]
    public async Task A_repository_attached_gives_its_API_to_the_space_and_detached_takes_it_back_on_every_replica()
    {
        var before = await OwnersAsync(second);
        var (attached, held) = await AttachAsync(Paiements, "Acme/Payments-API");
        var owned = await OwnersAsync(second);
        var (read, _) = await ReadContractsAsync();
        var (detached, left) = await Send(HttpMethod.Delete, $"{Paiements}?forge=github&repository={Uri.EscapeDataString(PaymentsApi)}", Administrator);
        var (refused, refusal) = await ReadContractsAsync();

        Assert.Equal(("[]", """["paiements"]""", "[]"), (before, owned, await OwnersAsync(second)));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (attached, detached));
        Assert.Equal("""[{"forge":"github","repository":"acme/payments-api","configured":false}]""", held.GetProperty("repositories").GetRawText());
        Assert.Equal("[]", left.GetProperty("repositories").GetRawText());
        Assert.Equal(["nadia: acme/payments-api False", "nadia: acme/payments-api True"], Told(left));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NotFound, "RepositoryNotReached"), (read, refused, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task What_the_settings_bind_is_told_apart_and_not_detached_here()
    {
        var (_, held) = await Send(HttpMethod.Get, Checkout, Administrator);
        var (status, refusal) = await Send(HttpMethod.Delete, Checkout + "?forge=github&repository=acme/checkout-api", Administrator);

        Assert.Equal("""[{"forge":"github","repository":"acme/checkout-api","configured":true}]""", held.GetProperty("repositories").GetRawText());
        Assert.Equal((HttpStatusCode.Conflict, "RepositoryBoundByConfiguration"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_repository_of_another_space_is_shared_once_its_name_is_confirmed_and_not_before()
    {
        await AttachAsync(Checkout, PaymentsApi);

        var (asked, refusal) = await AttachAsync(Paiements, PaymentsApi);
        var (wrong, _) = await AttachAsync(Paiements, PaymentsApi, "livraison", "Not A Space", null);
        var (confirmed, _) = await AttachAsync(Paiements, PaymentsApi, "checkout");

        Assert.Equal((HttpStatusCode.Conflict, "RepositoryAttachedElsewhere", """["checkout"]"""), (asked, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK), (wrong, confirmed));
        Assert.Equal("""["checkout","paiements"]""", await OwnersAsync(second));
    }

    [Theory]
    [InlineData("GET", "paiements", null)]
    [InlineData("PUT", "paiements", "acme/ledger")]
    [InlineData("PUT", "ghost", "acme/*")]
    [InlineData("DELETE", "checkout", "acme/checkout-api")]
    public async Task Who_does_not_administer_the_instance_gets_the_same_refusal_whatever_they_ask(string method, string space, string? repository)
    {
        await Send(HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", Administrator, new { kind = "group", name = "GRP-INES", role = "administrator" });

        var route = $"/api/admin/team-spaces/{space}/repositories" + (method == "DELETE" ? $"?forge=github&repository={repository}" : "");
        var (status, refusal) = await Send(new HttpMethod(method), route, "GRP-INES", method == "PUT" ? new { forge = "github", repository } : null);
        var (_, held) = await Send(HttpMethod.Get, Paiements, Administrator);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("[]", held.GetProperty("repositories").GetRawText());
    }

    [Theory]
    [InlineData("paiements", "github", "https://github.com/acme/payments-api", HttpStatusCode.UnprocessableEntity, "RepositoryNameUnreadable")]
    [InlineData("paiements", "gitlab", "acme/payments-api", HttpStatusCode.UnprocessableEntity, "RepositoryNameUnreadable")]
    [InlineData("paiements", "azure-devops", "contoso/Payments", HttpStatusCode.UnprocessableEntity, "RepositoryNameUnreadable")]
    [InlineData("paiements", null, null, HttpStatusCode.UnprocessableEntity, "RepositoryNameUnreadable")]
    [InlineData("ghost", "github", "acme/payments-api", HttpStatusCode.NotFound, "SpaceUnknown")]
    [InlineData("Not A Space", "github", "acme/payments-api", HttpStatusCode.NotFound, "SpaceUnknown")]
    public async Task What_names_no_repository_or_no_space_is_refused(string space, string? forge, string? repository, HttpStatusCode expected, string reason)
    {
        var (status, refusal) = await Send(HttpMethod.Put, $"/api/admin/team-spaces/{Uri.EscapeDataString(space)}/repositories", Administrator, new { forge, repository });

        Assert.Equal((expected, reason), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_journal_nobody_can_read_opens_no_right_and_leaves_the_catalogue_readable()
    {
        await AttachAsync(Paiements, PaymentsApi);
        await File.AppendAllTextAsync(Path.Combine(decisions.FullName, ".access", "repositories.jsonl"), "{ torn\n", Token);

        var (listed, refusal) = await Send(HttpMethod.Get, Paiements, Administrator);
        var (read, _) = await ReadContractsAsync();
        var (folder, closed) = await Send(HttpMethod.Get, "/api/team-folder", "paiements");
        var (search, found) = await Send(HttpMethod.Get, "/api/portal/search?q=api-paiement", "paiements", null, second);
        var (spaces, _) = await Send(HttpMethod.Get, "/api/admin/team-spaces", Administrator);
        var (roles, untold) = await Send(HttpMethod.Get, "/api/admin/team-spaces/paiements/roles", Administrator);
        var (own, _) = await Send(HttpMethod.Get, "/api/admin/team-spaces/paiements/roles", "paiements");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TeamRepositoriesUnreadable", HttpStatusCode.OK), (roles, Proposals.Refusal(untold), own));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TeamRepositoriesUnreadable", HttpStatusCode.ServiceUnavailable), (listed, Proposals.Refusal(refusal), read));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TeamRepositoriesUnreadable"), (folder, Proposals.Refusal(closed)));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (search, spaces));
        Assert.Equal("[]", Assert.Single(found.GetProperty("results").EnumerateArray()).GetProperty("owner").GetProperty("teams").GetRawText());
    }

    [Theory]
    [InlineData("roles")]
    [InlineData("personal-tokens")]
    public async Task A_journal_of_the_assignments_nobody_can_read_leaves_a_space_untold_to_an_administrator(string asked)
    {
        await AttachAsync(Paiements, PaymentsApi);
        await File.AppendAllTextAsync(Path.Combine(decisions.FullName, ".access", "api-assignments.jsonl"), "{ torn\n", Token);

        var (status, refusal) = await Send(HttpMethod.Get, "/api/admin/team-spaces/paiements/" + asked, Administrator);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ApiAssignmentsUnreadable"), (status, Proposals.Refusal(refusal)));
    }

    public ValueTask DisposeAsync()
    {
        first.Dispose();
        second.Dispose();
        decisions.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CatalogueEntry Imported(string api, string repository) => new(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
        new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([new RepositoryName(Forge.GitHub, repository)], [])))));

    private static IEnumerable<string> Told(JsonElement held) =>
        held.GetProperty("decisions").EnumerateArray().Select(decision => $"{decision.GetProperty("person")}: {decision.GetProperty("repository")} {decision.GetProperty("attached")}");

    /// <summary>The teams of api-paiement, as the search of the catalogue tells them.</summary>
    private static async Task<string> OwnersAsync(Replica replica)
    {
        var (_, found) = await Send(HttpMethod.Get, "/api/portal/search?q=api-paiement", "paiements", null, replica);
        return Assert.Single(found.GetProperty("results").EnumerateArray()).GetProperty("owner").GetProperty("teams").GetRawText();
    }

    /// <summary>A member of paiements chooses acme/payments-api on the second replica, to read its contracts.</summary>
    private Task<(HttpStatusCode Status, JsonElement Body)> ReadContractsAsync() =>
        Send(HttpMethod.Get, $"/api/team-space/setup/contracts?forge=github&repository={PaymentsApi}&files=api/*.yaml", "paiements", null, second);

    /// <summary>The administrator attaches this repository of GitHub, having read these spaces.</summary>
    private Task<(HttpStatusCode Status, JsonElement Body)> AttachAsync(string route, string repository, params string?[] confirmed) =>
        Send(HttpMethod.Put, route, Administrator, new { forge = "github", repository, confirmed });

    private Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null) => Send(method, route, groups, body, first);

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body, Replica replica)
    {
        using var client = replica.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }

    /// <summary>One replica of the instance, whose settings bind acme/checkout-api to checkout, with a forge that answers for every repository.</summary>
    private sealed class Replica(string decisions) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions,
            ["foundry.catalogue.projection-interval"] = "0",
            ["foundry.github.team-bindings"] = "checkout=acme/checkout-api",
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.AddSingleton<IBranchFiles, OneContract>());
        }
    }

    private sealed class OneContract : IBranchFiles
    {
        public ValueTask<BranchFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) => new(new BranchFiles(["api/payments.yaml"], false));
    }
}
