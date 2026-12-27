using System.Globalization;
using System.Net;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The claims on the APIs without owner (A4.4, A4.5) on one <see cref="AssignmentsReplica"/>: Claire contributes to paiements, Paul to checkout,
/// Marc reads paiements, all three by their verified address, and Nadia administers the instance. The journeys below read the same in every
/// storage mode.
/// </summary>
internal static class ClaimsReplica
{
    internal const string Mine = "/api/my-api-claims";
    internal const string Answers = "/api/admin/api-claims";
    internal const string Stock = "api-paiement";

    private const string Nobody = "GRP-ENTREPRISE";

    private static readonly string[] Lost = ["lumen-bank:api-paiement"];
    private static readonly string?[] Read = [null, "lumen-bank"];

    /// <summary>The catalogue of the replica, whose api-paiement has no owner, and the roles of the three.</summary>
    internal static async Task SeedClaimsAsync(this AssignmentsReplica replica)
    {
        await replica.SeedAsync();
        await replica.SendAsync(HttpMethod.Post, "/api/admin/team-spaces", AssignmentsReplica.Administrator, new { space = "checkout", name = "Équipe Checkout" });
        foreach (var (person, space, role) in new[] { ("claire", "paiements", "contributor"), ("marc", "paiements", "reader"), ("paul", "checkout", "contributor") })
        {
            await replica.GiveAsync(person, space, role);
        }
    }

    /// <summary>What a person asks signed in to the page, their address verified.</summary>
    internal static async Task<(HttpStatusCode Status, JsonElement Body)> AsAsync(this AssignmentsReplica replica, string person, HttpMethod method, string route, object? body = null,
        Action<HttpRequestMessage>? prepare = null)
    {
        using var client = replica.CreateClient();
        using var request = Proposals.Request(method, route, person == "nadia" ? AssignmentsReplica.Administrator : Nobody, body);
        request.Headers.Add(TestIdentity.SubjectHeader, person);
        request.Headers.Add(TestIdentity.EmailHeader, person + "@acme.example");
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        prepare?.Invoke(request);
        return await Proposals.SendAsync(client, request);
    }

    /// <summary>The identifier of the claim this person makes on api-paiement for their space.</summary>
    internal static async Task<string> ClaimedAsync(this AssignmentsReplica replica, string person)
    {
        var (status, mine) = await replica.AsAsync(person, HttpMethod.Post, Mine, new { api = Stock });
        Assert.Equal((HttpStatusCode.OK, "waiting", person), (status, Told(mine), mine.GetProperty("claim").GetProperty("person").GetString()));
        return mine.GetProperty("claim").GetProperty("id").GetString()!;
    }

    /// <summary>What this person reads of the claim of their space on api-paiement: its outcome, none without a claim, and who tells it.</summary>
    internal static async Task<(string? Outcome, string? Person)> StandingAsync(this AssignmentsReplica replica, string person)
    {
        var (_, mine) = await replica.AsAsync(person, HttpMethod.Get, $"{Mine}?api={Stock}");
        return (Told(mine), mine.GetProperty("claim") is { ValueKind: JsonValueKind.Object } claim ? claim.GetProperty("person").GetString() : null);
    }

    internal static string? Told(JsonElement mine) => mine.GetProperty("claim") is { ValueKind: JsonValueKind.Object } claim ? claim.GetProperty("outcome").GetString() : null;

    /// <summary>The claims Nadia reads: the API, the space and who asked, those that wait alone.</summary>
    internal static async Task<IReadOnlyList<string>> WaitingAsync(this AssignmentsReplica replica)
    {
        var (_, held) = await replica.AsAsync("nadia", HttpMethod.Get, Answers);
        return [.. held.GetProperty("claims").EnumerateArray().Select(claim => $"{claim.GetProperty("api")} · {claim.GetProperty("space")} · {claim.GetProperty("person")}")];
    }

    internal static Task HideAsync(this AssignmentsReplica replica) => replica.ShowAsync(ApiVisibility.Private);

    internal static Task ShowAsync(this AssignmentsReplica replica, ApiVisibility visibility) => replica.Services.GetRequiredService<IApiVisibilityJournalGateway>().RecordAsync(new ApiName(Stock), new VisibilityDecisionId(Guid.NewGuid()),
        new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, visibility), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("paiements")), DateTimeOffset.UnixEpoch)),
        TestContext.Current.CancellationToken);

    /// <summary>AC-01, AC-02 and AC-04: two spaces claim; the one validated owns the API, the other reads that it closed.</summary>
    internal static async Task ValidateOneOfTwoAsync(this AssignmentsReplica replica)
    {
        var id = await replica.ClaimedAsync("claire");
        await replica.ClaimedAsync("paul");
        var before = await replica.WaitingAsync();
        var (again, refusal) = await replica.AsAsync("claire", HttpMethod.Post, Mine, new { api = Stock });

        var (validated, left) = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/{id}/validation", new { });
        var (second, late) = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/{id}/refusal");

        Assert.Equal(["api-paiement · paiements · claire", "api-paiement · checkout · paul"], before);
        Assert.Equal((HttpStatusCode.Conflict, "ApiClaimAlreadyWaiting"), (again, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.OK, """{"claims":[]}"""), (validated, left.GetRawText()));
        Assert.Equal((HttpStatusCode.NotFound, "ApiClaimNotWaiting"), (second, Proposals.Refusal(late)));
        Assert.Equal((("validated", "nadia"), ("closedElsewhere", "paul")), (await replica.StandingAsync("claire"), await replica.StandingAsync("paul")));
        Assert.Equal("paiements", await replica.AssignedToAsync());
    }

    /// <summary>AC-03 and example 7: a claim refused, then another taken back, leave the API without owner and may be made again.</summary>
    internal static async Task RefuseThenWithdrawAsync(this AssignmentsReplica replica)
    {
        var (refused, _) = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/{await replica.ClaimedAsync("claire")}/refusal");
        var read = await replica.StandingAsync("claire");
        var second = await replica.ClaimedAsync("claire");
        var (others, kept) = await replica.AsAsync("paul", HttpMethod.Delete, $"{Mine}/{second}?api={Stock}");
        var (withdrawn, left) = await replica.AsAsync("claire", HttpMethod.Delete, $"{Mine}/{second}?api={Stock}");

        Assert.Equal((HttpStatusCode.OK, ("refused", "nadia")), (refused, read));
        Assert.Equal((HttpStatusCode.NotFound, "ApiClaimNotWaiting"), (others, Proposals.Refusal(kept)));
        Assert.Equal((HttpStatusCode.OK, """{"claimable":true,"withdrawable":false,"claim":null}"""), (withdrawn, left.GetRawText()));
        Assert.Equal((0, null), ((await replica.WaitingAsync()).Count, await replica.AssignedToAsync()));
    }

    /// <summary>An API whose partners lost it with its owner is opened to them again by a validation, once their slugs are confirmed.</summary>
    internal static async Task AskAboutThePartnersOfAClaimAsync(this AssignmentsReplica replica)
    {
        await replica.OpenThenWithdrawAsync();
        var route = $"{Answers}/{await replica.ClaimedAsync("claire")}/validation";

        var (_, held) = await replica.AsAsync("nadia", HttpMethod.Get, Answers);
        var (asked, refusal) = await replica.AsAsync("nadia", HttpMethod.Post, route);
        var before = await replica.ShownOutsideAsync();
        var (confirmed, _) = await replica.AsAsync("nadia", HttpMethod.Post, route, new { confirmed = Read });

        Assert.Equal("""[{"company":"lumen-bank","name":"Lumen Bank"}]""", held.GetProperty("claims")[0].GetProperty("partners").GetRawText());
        Assert.Equal((HttpStatusCode.Conflict, "ApiOpenToPartners", """["Lumen Bank"]"""), (asked, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal((false, HttpStatusCode.OK, true), (before, confirmed, await replica.ShownOutsideAsync()));
    }

    /// <summary>api-paiement, opened to Lumen Bank by its team, then left without owner.</summary>
    internal static async Task OpenThenWithdrawAsync(this AssignmentsReplica replica)
    {
        await replica.AssignAsync(Stock);
        await replica.SendAsync(HttpMethod.Post, "/api/admin/partner-companies", AssignmentsReplica.Administrator,
            new { name = "Lumen Bank", issuer = "https://id.lumenbank.example", administrator = "ana.silva@lumenbank.example" });
        await replica.GiveInesAsync();
        await replica.SendAsync(HttpMethod.Put, $"/api/portal/apis/{Stock}/partners/lumen-bank", "GRP-INES");
        await replica.SendAsync(HttpMethod.Delete, $"{AssignmentsReplica.Route}?api={Stock}", AssignmentsReplica.Administrator, new { confirmed = Lost });
    }

    /// <summary>The role of this person in this space; none takes the one they have.</summary>
    internal static async Task GiveAsync(this AssignmentsReplica replica, string person, string space, string? role)
    {
        var route = $"/api/admin/team-spaces/{space}/roles";
        var (given, _) = role is null
            ? await replica.SendAsync(HttpMethod.Delete, $"{route}?kind=person&name={person}@acme.example", AssignmentsReplica.Administrator)
            : await replica.SendAsync(HttpMethod.Put, route, AssignmentsReplica.Administrator, new { kind = "person", name = person + "@acme.example", role });
        Assert.Equal(HttpStatusCode.OK, given);
    }

    /// <summary>The space the journal of the assignments gives api-paiement to; none while it has no owner.</summary>
    internal static async Task<string?> AssignedToAsync(this AssignmentsReplica replica)
    {
        var (_, held) = await replica.SendAsync(HttpMethod.Get, AssignmentsReplica.Route, AssignmentsReplica.Administrator);
        return held.GetProperty("apis").EnumerateArray().Single(api => api.GetProperty("api").GetString() == Stock).GetProperty("assignedTo").GetString();
    }

    private static async Task<bool> ShownOutsideAsync(this AssignmentsReplica replica) =>
        (await replica.Services.GetRequiredService<IApisShownOutsideGateway>().ShownOutsideAsync(TestContext.Current.CancellationToken)).Hold(new ApiName(Stock));
}
