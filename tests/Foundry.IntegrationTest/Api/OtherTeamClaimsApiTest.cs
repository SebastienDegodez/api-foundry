using System.Net;
using Foundry.Api.Security;
using Foundry.Domain.Catalogue;
using Microsoft.Data.Sqlite;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The validation of a claim by another team through the HTTP API (A4.6, A4.7), in files and in SQLite: who validates is a person signed in to
/// the page, of another team and of none that claims, and what an administrator decided of the option is there after a restart.
/// </summary>
public sealed class OtherTeamClaimsApiTest : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-other-team-claims-");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_person_of_another_team_validates_and_nobody_of_the_claiming_team_does(string storage)
    {
        await using var replica = await StartedAsync(storage);

        await replica.ValidateByAnotherTeamAsync();
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Several_claims_are_kept_for_the_administrator(string storage)
    {
        await using var replica = await StartedAsync(storage);

        await replica.KeepSeveralClaimsForTheAdministratorAsync();
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Once_disabled_nothing_is_listed_nor_accepted_after_a_restart_too(string storage)
    {
        await using (var replica = await StartedAsync(storage))
        {
            await replica.DisableAsync();
        }

        await using var restarted = Replica(storage);

        Assert.Empty(await restarted.ToValidateAsync("paul"));
        Assert.Equal(["nadia · False"], await restarted.OptionJournalAsync());
        await restarted.DecideOptionAsync(true);
        Assert.Equal(["api-paiement · paiements · "], await restarted.ToValidateAsync("paul"));
    }

    // Paul's roles say it: a reader's role in paiements, given after the claim was made, is enough to belong to it.
    [Fact]
    public async Task The_membership_is_the_one_of_the_moment_of_the_validation()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");
        await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", AssignmentsReplica.Administrator, new { kind = "person", name = "paul@acme.example", role = "reader" });

        var (status, refusal) = await replica.ValidateAsOtherAsync("paul", id);

        Assert.Equal((HttpStatusCode.Forbidden, "MemberOfClaimingTeam"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["api-paiement · paiements · MemberOfClaimingTeam"], await replica.ToValidateAsync("paul"));
    }

    [Fact]
    public async Task Who_contributes_to_no_space_reads_nothing_and_validates_nothing()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("paul");

        var (reader, refusal) = await replica.ValidateAsOtherAsync("marc", id);

        Assert.Equal((HttpStatusCode.Forbidden, "OtherTeamNeeded"), (reader, Proposals.Refusal(refusal)));
        Assert.Empty(await replica.ToValidateAsync("marc"));
    }

    // Such a group is contributor of the space of its name for want of a decision, and its members make Foundry keep some work under that name by
    // themselves: neither makes Marc, a reader of paiements, somebody of another team, until an administrator names that space.
    [Fact]
    public async Task A_group_of_the_provider_no_administrator_vouched_for_validates_nothing()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("paul");
        Directory.CreateDirectory(Path.Combine(folder.FullName, "file", "tous-employes"));

        var read = await replica.ToValidateAsync("marc", OfEveryEmployee);
        var (status, refusal) = await replica.ValidateAsOtherAsync("marc", id, OfEveryEmployee);
        await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/tous-employes", AssignmentsReplica.Administrator, new { name = "Tous" });
        var named = await replica.ToValidateAsync("marc", OfEveryEmployee);

        Assert.Equal(["api-paiement · checkout · "], named);
        Assert.Empty(read);
        Assert.Equal((HttpStatusCode.Forbidden, "OtherTeamNeeded"), (status, Proposals.Refusal(refusal)));
    }

    // Public or open to a partner: one same reason, and neither the partner nor which of the two is told.
    [Theory]
    [InlineData("public")]
    [InlineData("partner")]
    public async Task An_API_that_would_be_read_outside_the_company_again_is_left_to_the_administrator(string outside)
    {
        await using var replica = await StartedAsync("file");
        await (outside == "public" ? replica.ShowAsync(ApiVisibility.Public) : replica.OpenThenWithdrawAsync());
        var id = await replica.ClaimedAsync("claire");

        var (_, read) = await replica.AsAsync("paul", HttpMethod.Get, OtherTeamClaimsReplica.Others);
        var (status, refusal) = await replica.ValidateAsOtherAsync("paul", id);

        Assert.Equal("ClaimKeptForAdministrator", read.GetProperty("claims")[0].GetProperty("obstacle").GetString());
        Assert.DoesNotContain("lumen", read.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal((HttpStatusCode.Conflict, "ClaimKeptForAdministrator", "[]"), (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
    }

    // Paul claims for paiements, leaves it, and is still of checkout: another person validates.
    [Fact]
    public async Task Who_made_the_claim_does_not_validate_it_once_out_of_the_team()
    {
        await using var replica = await StartedAsync("file");
        await replica.GiveAsync("paul", "paiements", "contributor");
        var (_, mine) = await replica.AsAsync("paul", HttpMethod.Post, ClaimsReplica.Mine, new { api = ClaimsReplica.Stock }, request => request.Headers.Add(CallerTeamSpace.Header, "paiements"));
        await replica.GiveAsync("paul", "paiements", null);

        var (status, refusal) = await replica.ValidateAsOtherAsync("paul", mine.GetProperty("claim").GetProperty("id").GetString()!);

        Assert.Equal((HttpStatusCode.Forbidden, "ClaimMadeByThemselves"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["api-paiement · paiements · ClaimMadeByThemselves"], await replica.ToValidateAsync("paul"));
    }

    // An agent of the person, a call that does not come from the page, and an identity without address, as a pipeline's or a service account's.
    [Theory]
    [InlineData(TestIdentity.AgentSpaceHeader)]
    [InlineData(TestIdentity.IssuedAtHeader)]
    [InlineData(TestIdentity.EmailHeader)]
    public async Task Only_a_person_signed_in_to_the_page_reads_and_validates(string header)
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");
        await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/checkout/roles", AssignmentsReplica.Administrator, new { kind = "group", name = "GRP-ENTREPRISE", role = "contributor" });

        var read = await replica.ToValidateAsync("paul", request => NotThePerson(request, header));
        var (status, refusal) = await replica.ValidateAsOtherAsync("paul", id, request => NotThePerson(request, header));
        var (decided, _) = await replica.AsAsync("nadia", HttpMethod.Patch, OtherTeamClaimsReplica.Option, new { active = false }, request => NotThePerson(request, header));

        Assert.Empty(read);
        Assert.Equal((HttpStatusCode.Forbidden, "ClaimNeedsAPerson", HttpStatusCode.Forbidden), (status, Proposals.Refusal(refusal), decided));
        Assert.Equal(["api-paiement · paiements · "], await replica.ToValidateAsync("paul"));
    }

    [Fact]
    public async Task The_claim_of_an_API_hidden_since_answers_as_one_nobody_made()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");
        await replica.HideAsync();

        var (hidden, refusal) = await replica.ValidateAsOtherAsync("paul", id);
        var (unknown, same) = await replica.ValidateAsOtherAsync("paul", "none");

        Assert.Empty(await replica.ToValidateAsync("paul"));
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound, same.GetRawText()), (hidden, unknown, refusal.GetRawText()));
    }

    [Fact]
    public async Task The_option_is_read_and_decided_by_the_administrators_of_the_instance_alone()
    {
        await using var replica = await StartedAsync("file");

        var (read, refusal) = await replica.AsAsync("paul", HttpMethod.Get, OtherTeamClaimsReplica.Option);
        var (decided, _) = await replica.AsAsync("paul", HttpMethod.Patch, OtherTeamClaimsReplica.Option, new { active = false });
        var (_, untouched) = await replica.AsAsync("nadia", HttpMethod.Patch, OtherTeamClaimsReplica.Option, new { });

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator", HttpStatusCode.Forbidden), (read, Proposals.Refusal(refusal), decided));
        Assert.Equal("""{"active":true,"decisions":[]}""", untouched.GetRawText());
    }

    [Fact]
    public async Task An_option_nobody_can_read_leaves_the_administrator_validate_alone()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");
        await replica.DecideOptionAsync(false);
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "file", ".access", "other-team-validation.jsonl"), "{\"active\":\"perhaps\"}\n", TestContext.Current.CancellationToken);

        var (read, refusal) = await replica.AsAsync("paul", HttpMethod.Get, OtherTeamClaimsReplica.Others);
        var (validated, _) = await replica.ValidateAsOtherAsync("paul", id);
        var (administrator, _) = await replica.AsAsync("nadia", HttpMethod.Post, $"{ClaimsReplica.Answers}/{id}/validation", new { });

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "OtherTeamValidationUnreadable", HttpStatusCode.ServiceUnavailable), (read, Proposals.Refusal(refusal), validated));
        Assert.Equal(HttpStatusCode.OK, administrator);
    }

    private static void OfEveryEmployee(HttpRequestMessage request)
    {
        request.Headers.Remove(TestIdentity.Header);
        request.Headers.Add(TestIdentity.Header, "tous-employes");
        request.Headers.Add(CallerTeamSpace.Header, "tous-employes");
    }

    /// <summary>The same call without what makes it the person's own, or by their agent for checkout.</summary>
    private static void NotThePerson(HttpRequestMessage request, string header)
    {
        request.Headers.Add(CallerTeamSpace.Header, "checkout");
        if (!request.Headers.Remove(header))
        {
            request.Headers.Add(header, "checkout");
        }
    }

    private async Task<AssignmentsReplica> StartedAsync(string storage)
    {
        var replica = Replica(storage);
        await replica.SeedClaimsAsync();
        return replica;
    }

    /// <summary>A replica whose state is in files, or in the SQLite database of this test.</summary>
    private AssignmentsReplica Replica(string storage) => new(folder.CreateSubdirectory(storage).FullName, PersonalTokenHost.StorageIn(folder.FullName, storage));
}
