using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The validation of a claim by another team (A4.6, A4.7) on the replica of <see cref="ClaimsReplica"/>: Claire claims for paiements, Paul, of
/// checkout, validates. The journeys read the same in every storage mode.
/// </summary>
internal static class OtherTeamClaimsReplica
{
    internal const string Others = "/api/api-claims";
    internal const string Option = "/api/admin/api-claim-validation";

    /// <summary>What this person reads to validate: the API, the space, and what keeps them from it.</summary>
    internal static async Task<IReadOnlyList<string>> ToValidateAsync(this AssignmentsReplica replica, string person, Action<HttpRequestMessage>? prepare = null)
    {
        var (status, held) = await replica.AsAsync(person, HttpMethod.Get, Others, prepare: prepare);
        Assert.Equal(HttpStatusCode.OK, status);
        return ToValidate(held);
    }

    internal static Task<(HttpStatusCode Status, JsonElement Body)> ValidateAsOtherAsync(this AssignmentsReplica replica, string person, string claim, Action<HttpRequestMessage>? prepare = null) =>
        replica.AsAsync(person, HttpMethod.Post, $"{Others}/{claim}/validation", prepare: prepare);

    internal static Task<(HttpStatusCode Status, JsonElement Body)> DecideOptionAsync(this AssignmentsReplica replica, bool active) =>
        replica.AsAsync("nadia", HttpMethod.Patch, Option, new { active });

    /// <summary>AC-01 and AC-02: neither Claire nor her claim's own team validates; Paul reads the API, the space and the date alone, and validates.</summary>
    internal static async Task ValidateByAnotherTeamAsync(this AssignmentsReplica replica)
    {
        var id = await replica.ClaimedAsync("claire");
        var (own, refusal) = await replica.ValidateAsOtherAsync("claire", id);
        var (_, read) = await replica.AsAsync("paul", HttpMethod.Get, Others);

        var (validated, left) = await replica.ValidateAsOtherAsync("paul", id);
        var (again, late) = await replica.ValidateAsOtherAsync("paul", id);

        Assert.Equal((HttpStatusCode.Forbidden, "MemberOfClaimingTeam"), (own, Proposals.Refusal(refusal)));
        Assert.Equal(["api-paiement · paiements · "], ToValidate(read));
        Assert.Equal(["id", "api", "space", "at", "obstacle"], read.GetProperty("claims")[0].EnumerateObject().Select(field => field.Name));
        Assert.Equal((HttpStatusCode.OK, """{"claims":[]}"""), (validated, left.GetRawText()));
        Assert.Equal((HttpStatusCode.NotFound, "ApiClaimNotWaiting"), (again, Proposals.Refusal(late)));
        Assert.Equal((("validated", "paul"), "paiements"), (await replica.StandingAsync("claire"), await replica.AssignedToAsync()));
    }

    /// <summary>AC-03: a second team claims the API after Paul read the first claim; what he validates is refused, and Nadia decides.</summary>
    internal static async Task KeepSeveralClaimsForTheAdministratorAsync(this AssignmentsReplica replica)
    {
        await replica.SendAsync(HttpMethod.Post, "/api/admin/team-spaces", AssignmentsReplica.Administrator, new { space = "livraison", name = "Équipe Livraison" });
        await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/livraison/roles", AssignmentsReplica.Administrator, new { kind = "person", name = "yann@acme.example", role = "administrator" });
        var id = await replica.ClaimedAsync("claire");
        var before = await replica.ToValidateAsync("paul");
        await replica.ClaimedAsync("yann");

        var (status, refusal) = await replica.ValidateAsOtherAsync("paul", id);
        var after = await replica.ToValidateAsync("paul");
        var kept = await replica.AssignedToAsync();
        var (decided, _) = await replica.AsAsync("nadia", HttpMethod.Post, $"{ClaimsReplica.Answers}/{id}/validation", new { });

        Assert.Equal(["api-paiement · paiements · "], before);
        Assert.Equal((HttpStatusCode.Conflict, "SeveralTeamsClaim", null), (status, Proposals.Refusal(refusal), kept));
        Assert.Equal(["api-paiement · paiements · SeveralTeamsClaim", "api-paiement · livraison · SeveralTeamsClaim"], after);
        Assert.Equal((HttpStatusCode.OK, "paiements"), (decided, await replica.AssignedToAsync()));
    }

    /// <summary>AC-04: Nadia disables the option, traced: nothing is listed nor accepted any more; what holds already is not recorded.</summary>
    internal static async Task DisableAsync(this AssignmentsReplica replica)
    {
        var id = await replica.ClaimedAsync("claire");
        await replica.DecideOptionAsync(true);

        var (decided, held) = await replica.DecideOptionAsync(false);
        await replica.DecideOptionAsync(false);
        var (status, refusal) = await replica.ValidateAsOtherAsync("paul", id);

        Assert.Equal((HttpStatusCode.OK, false), (decided, held.GetProperty("active").GetBoolean()));
        Assert.Empty(await replica.ToValidateAsync("paul"));
        Assert.Equal((HttpStatusCode.Forbidden, "OtherTeamValidationDisabled"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["nadia · False"], await replica.OptionJournalAsync());
        Assert.Equal(["api-paiement · paiements · claire"], await replica.WaitingAsync());
        Assert.Null(await replica.AssignedToAsync());
    }

    internal static async Task<IReadOnlyList<string>> OptionJournalAsync(this AssignmentsReplica replica)
    {
        var (_, held) = await replica.AsAsync("nadia", HttpMethod.Get, Option);
        return [.. held.GetProperty("decisions").EnumerateArray().Select(decision => $"{decision.GetProperty("person")} · {decision.GetProperty("active").GetBoolean()}")];
    }

    private static IReadOnlyList<string> ToValidate(JsonElement held) =>
        [.. held.GetProperty("claims").EnumerateArray().Select(claim => $"{claim.GetProperty("api")} · {claim.GetProperty("space")} · {claim.GetProperty("obstacle")}")];
}
