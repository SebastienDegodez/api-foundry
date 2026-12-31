using System.Net;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The creation and the names of the team spaces through the HTTP API (A2.2, principle 7), kept by a host in files: an
/// administrator creates one, opens it to a group and renames it, and its members read its name; an identifier taken by a space of
/// any origin is refused; whoever does not administer the instance is refused the same way, whatever they type.
/// </summary>
public sealed class TeamSpaceAdministrationApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Administrator = "foundry-admins";
    private const string Spaces = "/api/admin/team-spaces";

    [Fact]
    public async Task An_administrator_creates_a_space_opens_it_to_a_group_then_renames_it()
    {
        const string Group = "GRP-SEC-PAY-0042";

        var (created, first) = await Send(HttpMethod.Post, Spaces, Administrator, new { space = "paiements", name = "Équipe Paiements" });
        await Send(HttpMethod.Put, Spaces + "/paiements/roles", Administrator, new { kind = "group", name = Group, role = "contributor" });
        var (_, mine) = await Send(HttpMethod.Get, "/api/my-team-spaces", Group);
        var (renamed, second) = await Send(HttpMethod.Put, Spaces + "/paiements", Administrator, new { name = "Paiements Europe" });
        var (_, read) = await Send(HttpMethod.Get, Spaces, Group);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (created, renamed));
        Assert.Equal(["nadia: paiements True  -> Équipe Paiements"], Told(first));
        Assert.Equal(["nadia: paiements False Équipe Paiements -> Paiements Europe", "nadia: paiements True  -> Équipe Paiements"], Told(second));
        Assert.Equal(("paiements", "Équipe Paiements"), (mine.GetProperty("spaces")[0].GetProperty("name").GetString(), mine.GetProperty("spaces")[0].GetProperty("displayName").GetString()));
        Assert.Equal("""{"spaces":["paiements"],"manageable":false,"names":[{"space":"paiements","name":"Paiements Europe"}],"decisions":[]}""", read.GetRawText());
    }

    [Fact]
    public async Task An_identifier_a_space_born_from_a_role_has_is_taken()
    {
        // A role given before a space had to be known first.
        var journal = host.Services.GetRequiredService<IRoleJournalGateway>();
        var born = await journal.ReadAsync(new TeamSpaceId("born-team"), TestContext.Current.CancellationToken);
        await journal.RecordAsync(born.Space, new RoleDecisionId(Guid.NewGuid()),
            born.Decide(GroupName.Named("acme/auditors")!, SpaceRole.Reader, new RoleTrace("nadia", DateTimeOffset.UnixEpoch))!, TestContext.Current.CancellationToken);

        var (status, refusal) = await Send(HttpMethod.Post, Spaces, Administrator, new { space = "born-team", name = "Born" });

        Assert.Equal((HttpStatusCode.Conflict, "SpaceIdentifierTaken"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_space_renamed_keeps_its_API_in_the_catalogue_and_one_whose_work_is_kept_is_taken()
    {
        using var inService = new HostInService();
        await inService.SeedAsync(TestContext.Current.CancellationToken);

        var (renamed, _) = await Send(HttpMethod.Put, Spaces + "/payments-team", Administrator, new { name = "Paiements Europe" }, inService);
        var (_, found) = await Send(HttpMethod.Get, "/api/portal/search?q=acme", "payments-team", null, inService);
        var (created, refusal) = await Send(HttpMethod.Post, Spaces, Administrator, new { space = "audited-team", name = "Another team" }, inService);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Conflict, "SpaceIdentifierTaken"), (renamed, created, Proposals.Refusal(refusal)));
        var api = Assert.Single(found.GetProperty("results").EnumerateArray());
        Assert.Equal("""["payments-team"]""", api.GetProperty("owner").GetProperty("teams").GetRawText());
    }

    // FR-607: a common word given as a name withholds the guides that write it, and still does once the space has another name.
    [Fact]
    public async Task A_guide_that_writes_a_name_a_space_has_or_had_is_withheld_from_the_partners()
    {
        using var open = new HostWithPartner();
        await open.SeedAsync();
        var before = await open.ExplanationAsync();

        await Send(HttpMethod.Post, Spaces, Administrator, new { space = "acomptes", name = "Remboursement" }, open);
        var named = await open.ExplanationAsync();
        await Send(HttpMethod.Put, Spaces + "/acomptes", Administrator, new { name = "Équipe Acomptes" }, open);
        var renamed = await open.ExplanationAsync();

        Assert.Equal(("Envoyez reason à chaque remboursement.", null, null), (before, named, renamed));
    }

    [Theory]
    [InlineData("Paiements", "Paiements", "SpaceIdentifierUnreadable")]
    [InlineData("foundry-admins", "Administrators", "SpaceIdentifierReserved")]
    [InlineData("hostile-team", "Paiements\u202Eeporue", "SpaceNameUnreadable")]
    [InlineData(null, null, "SpaceIdentifierUnreadable")]
    public async Task What_cannot_name_a_space_is_refused(string? space, string? name, string reason)
    {
        var (status, refusal) = await Send(HttpMethod.Post, Spaces, Administrator, new { space, name });

        Assert.Equal((HttpStatusCode.UnprocessableEntity, reason), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_space_nobody_knows_is_not_renamed()
    {
        var (status, refusal) = await Send(HttpMethod.Put, Spaces + "/ghost-team", Administrator, new { name = "Ghost" });

        Assert.Equal((HttpStatusCode.NotFound, "SpaceUnknown"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("livraison", "Livraison")]
    [InlineData("payments-team", "Payments")]
    [InlineData("Not A Space", "")]
    public async Task Who_does_not_administer_the_instance_gets_the_same_refusal_whatever_they_type(string space, string name)
    {
        var (creation, refused) = await Send(HttpMethod.Post, Spaces, Proposals.TeamSpace, new { space, name });
        var (renaming, unnamed) = await Send(HttpMethod.Put, $"{Spaces}/{Uri.EscapeDataString(space)}", Proposals.TeamSpace, new { name });
        var (_, listed) = await Send(HttpMethod.Get, Spaces, Administrator);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (creation, Proposals.Refusal(refused)));
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (renaming, Proposals.Refusal(unnamed)));
        Assert.DoesNotContain("livraison", listed.GetProperty("spaces").EnumerateArray().Select(known => known.GetString()));
    }

    private static IEnumerable<string> Told(JsonElement spaces) => spaces.GetProperty("decisions").EnumerateArray()
        .Where(decision => decision.GetProperty("space").GetString() == "paiements")
        .Select(decision => $"{decision.GetProperty("person")}: {decision.GetProperty("space")} {decision.GetProperty("created")} {decision.GetProperty("from")} -> {decision.GetProperty("to")}");

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null, FoundryHost? other = null)
    {
        using var client = (other ?? host).CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }

    /// <summary>A host in service: its catalogue holds acme-payments of payments-team, and it kept the audits of audited-team, which nothing else names.</summary>
    private sealed class HostInService : FoundryHost
    {
        private static readonly DateTimeOffset LastPass = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-spaces-in-service-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
                [new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.1.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(LastPass)))],
                LastPass), cancellationToken);
            await new FileContractAudits(decisions.FullName).ReplaceAsync(new TeamSpaceId("audited-team"), SourceKind.File, null, [], cancellationToken);
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.catalogue.projection-interval"] = "0",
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

    /// <summary>A host whose acme-payments is open to Lumen Bank, with the guide <see cref="PartnerChangesSeed"/> published.</summary>
    private sealed class HostWithPartner : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-spaces-with-partner-");

        public Task SeedAsync() => PartnerChangesSeed.WriteAsync(decisions.FullName, TestContext.Current.CancellationToken);

        /// <summary>What Lumen Bank reads of the guide after the next pass of the partner views.</summary>
        public async Task<string?> ExplanationAsync()
        {
            var token = TestContext.Current.CancellationToken;
            await CatalogueModule.PartnerProjectionPassOf(Services)(PassId.New(), token);
            var view = await new FilePartnerCatalogueStore(decisions.FullName).ReadAsync(new PartnerCompanyId("lumen-bank"), token);
            return Assert.Single(Assert.Single(view!.Content(new ApiName("acme-payments"))!.Changes).Changes).Guide.Text.Explanation;
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.catalogue.projection-interval"] = "0",
            ["foundry.catalogue.partner-projection-interval"] = "0",
            ["foundry.partners"] = "lumen-bank",
            ["foundry.partner.lumen-bank.name"] = "Lumen Bank",
            ["foundry.partner.lumen-bank.issuer"] = "https://sso.lumenbank.example",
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
