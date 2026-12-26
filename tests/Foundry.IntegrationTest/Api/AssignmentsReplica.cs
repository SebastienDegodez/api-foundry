using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// One replica of an instance whose settings bind acme/checkout-api to checkout, where an administrator assigns the APIs (A4.1), its
/// state kept as <paramref name="state"/> says, in files otherwise. The two journeys below read the same in every storage mode.
/// </summary>
internal sealed class AssignmentsReplica(string decisions, IReadOnlyDictionary<string, string>? state = null) : FoundryHost
{
    internal const string Administrator = "foundry-admins";
    internal const string Route = "/api/admin/api-assignments";

    private static readonly string?[] Followed = ["lumen-bank"];
    private static readonly string?[] Lost = [null, "nordia", "lumen-bank:api-paiement"];

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>(state ?? new Dictionary<string, string>())
    {
        ["foundry.decisions.directory"] = decisions,
        ["foundry.catalogue.projection-interval"] = "0",
        ["foundry.github.team-bindings"] = "checkout=acme/checkout-api",
    };

    /// <summary>The catalogue of the last pass, api-facture imported from the repository of checkout and api-paiement from one no space has; and the space paiements.</summary>
    internal async Task SeedAsync()
    {
        await Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
            [Imported("api-facture", "acme/checkout-api"), Imported("api-paiement", "acme/lost-api")], DateTimeOffset.UtcNow), Token);
        await SendAsync(HttpMethod.Post, "/api/admin/team-spaces", Administrator, new { space = "paiements", name = "Équipe Paiements" });
    }

    /// <summary>
    /// An API open to a partner is transferred, then withdrawn, once the slug of the partner is confirmed, and not before (A4.3): for the
    /// withdrawal, which leaves it without owner, the loss itself. It is then no longer shown outside (A4.2).
    /// </summary>
    internal async Task AskAboutThePartnersAsync()
    {
        await AssignAsync("api-paiement");
        await SendAsync(HttpMethod.Post, "/api/admin/partner-companies", Administrator,
            new { name = "Lumen Bank", issuer = "https://id.lumenbank.example", administrator = "ana.silva@lumenbank.example" });
        await GiveInesAsync();
        var (opened, _) = await SendAsync(HttpMethod.Put, "/api/portal/apis/api-paiement/partners/lumen-bank", "GRP-INES");

        var (asked, refusal) = await AssignAsync("api-paiement", space: "checkout");
        var (wrong, _) = await AssignAsync("api-paiement", ["nordia", null], "checkout");
        var (confirmed, held) = await AssignAsync("api-paiement", ["lumen-bank"], "checkout");
        var (unread, _) = await SendAsync(HttpMethod.Delete, Route + "?api=api-paiement", Administrator);
        var (follows, lost) = await SendAsync(HttpMethod.Delete, Route + "?api=api-paiement", Administrator, new { confirmed = Followed });
        var before = await ShownOutsideAsync("api-paiement");
        var (withdrawn, _) = await SendAsync(HttpMethod.Delete, Route + "?api=api-paiement", Administrator, new { confirmed = Lost });

        Assert.Equal(HttpStatusCode.OK, opened);
        Assert.Equal((HttpStatusCode.Conflict, "ApiOpenToPartners", """["Lumen Bank"]"""), (asked, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK, HttpStatusCode.Conflict, HttpStatusCode.OK), (wrong, confirmed, unread, withdrawn));
        Assert.Equal((HttpStatusCode.Conflict, "PartnersLoseAccess", """["api-paiement (Lumen Bank)","lumen-bank:api-paiement"]"""),
            (follows, Proposals.Refusal(lost), lost.GetProperty("parameters").GetRawText()));
        Assert.Equal((true, false), (before, await ShownOutsideAsync("api-paiement")));
        Assert.Contains("""[{"company":"lumen-bank","name":"Lumen Bank"}]""", held.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("partners").GetRawText()));
    }

    /// <summary>The right Karim was given on api-facture alone, in checkout, is withdrawn in the name of the administrator who assigns the API elsewhere (A4.1).</summary>
    internal async Task WithdrawTheRightGivenOnTheApiAloneAsync()
    {
        const string Rights = "/api/admin/team-spaces/checkout/api-rights";
        var (given, before) = await SendAsync(HttpMethod.Put, Rights, Administrator, new { kind = "person", name = "karim@acme.example", api = "api-facture", right = "modify" });

        await AssignAsync("api-facture");
        var (_, after) = await SendAsync(HttpMethod.Get, Rights, Administrator);

        Assert.Equal((HttpStatusCode.OK, 1, 0), (given, before.GetProperty("given").GetArrayLength(), after.GetProperty("given").GetArrayLength()));
        Assert.Equal((1, 2), (before.GetProperty("decisions").GetArrayLength(), after.GetProperty("decisions").GetArrayLength()));
    }

    private async Task<bool> ShownOutsideAsync(string api) => (await Services.GetRequiredService<IApisShownOutsideGateway>().ShownOutsideAsync(Token)).Hold(new ApiName(api));

    /// <summary>The group of Inès administers paiements, and nothing else.</summary>
    internal Task GiveInesAsync() => SendAsync(HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", Administrator, new { kind = "group", name = "GRP-INES", role = "administrator" });

    internal Task<(HttpStatusCode Status, JsonElement Body)> AssignAsync(string api, string?[]? confirmed = null, string space = "paiements") =>
        SendAsync(HttpMethod.Put, Route, Administrator, new { api, space, confirmed });

    internal async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string route, string groups, object? body = null)
    {
        using var client = CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CatalogueEntry Imported(string api, string repository) => new(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
        new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([new RepositoryName(Forge.GitHub, repository)], [])))));
}
