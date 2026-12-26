using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ApiClaims;

/// <summary>
/// The journal of the claims on the APIs (A4.4, A4.5), in the files the replicas share and in the SQLite database of the state: of two answers
/// given at once on two replicas one counts, a claim is made once, an API assigned directly at the same moment is not taken back, an answer
/// cut short leaves the claim waiting, and a line nobody can read lets nobody claim nor answer.
/// </summary>
public sealed class ApiClaimJournalsTest : IDisposable
{
    private const int Rounds = 20;
    private const string Id = "5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11";

    private static readonly TeamSpaceId Payments = new("paiements");
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly RepositoryName StockApi = new(Forge.GitHub, "acme/stock-api");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-claim-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public static TheoryData<string, bool> ModesAndAnswers => new() { { "file", true }, { "file", false }, { "sqlite", true }, { "sqlite", false } };

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(ModesAndAnswers))]
    public async Task Of_a_validation_and_a_refusal_or_a_withdrawal_at_once_one_counts_and_the_owner_agrees_with_it(string mode, bool refusal)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        for (var round = 0; round < Rounds; round++)
        {
            var api = new ApiName($"api-{round}");
            var claim = await ClaimedAsync(first.Claims, api, Payments);

            var answers = await Task.WhenAll(
                Task.Run(() => AnsweredAsync(() => ValidateAsync(first.Claims, claim)), Stop),
                Task.Run(() => AnsweredAsync(() => second.Claims.RecordAsync((claims, _) => Task.FromResult(
                    refusal ? claims.Refuse(claim.Id, Held(api), By("Nadia")) : claims.Withdraw(claim.Id, [Payments], Held(api), By("Claire"))), Stop)), Stop));

            Assert.Single(answers, answered => answered);
            Assert.Equal(answers[0] ? Payments : null, (await second.Owners.Assignments.ReadAsync(Stop)).InForce().SpaceOf(api));
            var read = (await second.Claims.ReadAsync(Stop)).ReadBy(claim.Wanted, answers[0] ? Held(api, Payments) : Held(api))?.Standing;
            Assert.Equal(answers[0] ? new ApiClaimStanding(ApiClaimOutcome.Validated, By("Nadia")) : refusal ? new ApiClaimStanding(ApiClaimOutcome.Refused, By("Nadia")) : null, read);
        }
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_two_claims_validated_at_once_one_gives_the_API_and_the_other_is_closed(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        for (var round = 0; round < Rounds; round++)
        {
            var api = new ApiName($"api-{round}");
            var (ours, theirs) = (await ClaimedAsync(first.Claims, api, Payments), await ClaimedAsync(second.Claims, api, Checkout));

            var answers = await Task.WhenAll(
                Task.Run(() => AnsweredAsync(() => ValidateAsync(first.Claims, ours)), Stop),
                Task.Run(() => AnsweredAsync(() => ValidateAsync(second.Claims, theirs)), Stop));

            Assert.Single(answers, answered => answered);
            var assignments = await first.Owners.Assignments.ReadAsync(Stop);
            Assert.Equal(answers[0] ? Payments : Checkout, assignments.InForce().SpaceOf(api));
            Assert.Single(assignments.Journal(), decision => decision.Change.Subject.Api == api);
            Assert.Empty((await first.Claims.ReadAsync(Stop)).Waiting(Held(api)));
        }
    }

    // At the worst moment: the validation was decided from an API without owner, and its line is not written yet.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_API_assigned_directly_while_a_claim_is_validated_ends_where_the_administrator_assigned_it(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        var claim = await ClaimedAsync(first.Claims, new ApiName("api-stock"), Payments);
        var directly = Task.CompletedTask;

        await first.Claims.ValidateAsync(NewId(), (claims, _) =>
        {
            var answer = claims.Validate(claim, Held(claim.Wanted.Api), Nobody, By("Nadia"));
            directly = Task.Run(() => AssignAsync(second.Owners, Checkout), Stop);
            SpinWait.SpinUntil(() => directly.IsCompleted, TimeSpan.FromMilliseconds(300));
            return Task.FromResult(answer);
        }, Stop);
        await directly;

        Assert.Equal(Checkout, (await first.Owners.Assignments.ReadAsync(Stop)).InForce().SpaceOf(claim.Wanted.Api));
        Assert.Equal(ApiClaimOutcome.ClosedElsewhere, (await second.Claims.ReadAsync(Stop)).ReadBy(claim.Wanted, Held(claim.Wanted.Api, Checkout))!.Standing.Outcome);
    }

    // The owner was read before the claim was written: what the API receives meanwhile closes the claim, even once it is lost again.
    [Fact]
    public async Task An_owner_received_while_a_claim_is_recorded_closes_it()
    {
        var (first, second) = (Replica("file"), Replica("file"));
        var claim = new ApiClaim(new ApiClaimId(Guid.NewGuid()), new ApiAssignment(new ApiName("api-stock"), Payments));

        await first.Claims.RecordAsync(async (claims, _) =>
        {
            await AssignAsync(second.Owners, Checkout);
            await second.Owners.Assignments.RecordAsync(NewId(),
                (held, _) => Task.FromResult(held.Withdraw(claim.Wanted.Api, new PartnersOnceWithdrawn([], LoseIt: false), PartnersRead.None, By("Nadia"))), Stop);
            return claims.Claim(claim, Held(claim.Wanted.Api), By("Claire"));
        }, Stop);

        Assert.Empty((await first.Claims.ReadAsync(Stop)).Waiting(Held(claim.Wanted.Api)));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Of_the_same_claim_made_at_once_one_waits(string mode)
    {
        var replicas = Enumerable.Range(0, 8).Select(_ => Replica(mode)).ToList();

        var refusals = await Task.WhenAll(replicas.Select(replica => Task.Run(async () => await Record.ExceptionAsync(() => ClaimedAsync(replica.Claims, new ApiName("api-stock"), Payments)), Stop)));

        Assert.Equal(1, refusals.Count(refusal => refusal is null));
        Assert.Equal(7, refusals.Count(refusal => refusal is ApiClaimAlreadyWaitingException));
        Assert.Single((await replicas[0].Claims.ReadAsync(Stop)).Waiting(Held(new ApiName("api-stock"))));
    }

    // The only write of a validation is the assignment: cut short, nothing was given and the claim still waits.
    [Fact]
    public async Task A_validation_cut_short_by_a_crash_leaves_the_claim_waiting()
    {
        var claims = Replica("file").Claims;
        var claim = await ClaimedAsync(claims, new ApiName("api-stock"), Payments);
        await File.WriteAllTextAsync(FileOf("api-assignments"), """{"id":"1","step":"assig""", Stop);

        Assert.Single((await claims.ReadAsync(Stop)).Waiting(Held(claim.Wanted.Api)));
        await ValidateAsync(claims, claim);

        Assert.Empty((await claims.ReadAsync(Stop)).Waiting(Held(claim.Wanted.Api)));
    }

    // An assignment made directly keeps the very line an earlier version writes and reads.
    [Fact]
    public async Task Only_the_line_of_a_validation_names_a_claim()
    {
        var (claims, owners) = Replica("file");
        var claim = await ClaimedAsync(claims, new ApiName("api-devis"), Payments);
        await AssignAsync(owners, Checkout);
        await ValidateAsync(claims, claim);

        var lines = await File.ReadAllLinesAsync(FileOf("api-assignments"), Stop);

        Assert.DoesNotContain("claim", lines[0], StringComparison.Ordinal);
        Assert.EndsWith($"\"claim\":\"{claim.Id.Text}\"}}", lines[1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("api-claims", "{ torn")]
    [InlineData("api-claims", "null")]
    [InlineData("api-claims", """{"id":"not one","step":"claimed","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"validated","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"Paiements !","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","assignments":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"svn","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("api-claims", """{"id":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","step":"refused","api":"api-stock","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"yesterday"}""")]
    [InlineData("api-assignments", """{"id":"1","step":"assigned","api":"api-devis","space":"paiements","person":"Nadia","at":"2027-01-12T09:00:00Z","claim":"not one"}""")]
    [InlineData("repositories", "{ torn")]
    public async Task A_line_nobody_can_read_lets_nobody_claim_nor_answer_and_the_operator_is_told_once(string journal, string damage)
    {
        var claims = Replica("file").Claims;
        var claim = await ClaimedAsync(claims, new ApiName("api-stock"), Payments);
        await File.AppendAllTextAsync(FileOf(journal), damage + "\n", Stop);
        var kept = await File.ReadAllTextAsync(FileOf("api-claims"), Stop);
        told.Clear();

        await Assert.ThrowsAsync<ApiClaimsUnreadableException>(() => claims.ReadAsync(Stop));
        await Assert.ThrowsAsync<ApiClaimsUnreadableException>(() => ValidateAsync(claims, claim));
        await Assert.ThrowsAsync<ApiClaimsUnreadableException>(() => claims.RecordAsync((held, _) => Task.FromResult(held.Refuse(claim.Id, Held(claim.Wanted.Api), By("Nadia"))), Stop));

        Assert.Equal(kept, await File.ReadAllTextAsync(FileOf("api-claims"), Stop));
        Assert.Single(told, line => line.StartsWith("No API is claimed and no claim is answered while the journal", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Each_step_reads_back_as_recorded_and_the_operator_is_told_again_once_it_was_repaired()
    {
        var claims = Replica("file").Claims;
        await ClaimedAsync(claims, new ApiName("API Stock / v2"), Payments, new ApiClaimId(Guid.Parse(Id)));
        var kept = await File.ReadAllTextAsync(FileOf("api-claims"), Stop);
        Assert.Equal($$"""{"id":"{{Id}}","step":"claimed","api":"API Stock / v2","space":"paiements","assignments":0,"repositories":0,"importedFrom":[{"forge":"github","repository":"acme/stock-api"}],"person":"Claire","at":"2027-01-12T09:00:00Z"}""" + "\n", kept);

        for (var time = 1; time <= 2; time++)
        {
            await File.AppendAllTextAsync(FileOf("api-claims"), "{ torn\n", Stop);
            await Assert.ThrowsAsync<ApiClaimsUnreadableException>(() => claims.ReadAsync(Stop));
            Assert.Equal(time, told.Count);
            await File.WriteAllTextAsync(FileOf("api-claims"), kept, Stop);
            Assert.Single((await claims.ReadAsync(Stop)).Waiting(Held(new ApiName("API Stock / v2"))));
        }
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static ConfirmedPartners Nobody => new([], PartnersRead.None);

    private static ApiAssignmentDecisionId NewId() => new(Guid.NewGuid());

    private static ApiAssignmentTrace By(string person) => new(person, new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    /// <summary>This API as the last pass read it, owned by these spaces.</summary>
    private static ApiProvenances Held(ApiName api, params TeamSpaceId[] owners) =>
        new([new ApiProvenance(new ApiOwnership(new ApiIdentity(api, new ApiVersion("1.4.0")), ApiOwner.Of(owners)), [StockApi])], new HashSet<ApiName>());

    private static async Task<ApiClaim> ClaimedAsync(ApiClaimJournal journal, ApiName api, TeamSpaceId space, ApiClaimId? id = null)
    {
        var claim = new ApiClaim(id ?? new ApiClaimId(Guid.NewGuid()), new ApiAssignment(api, space));
        await journal.RecordAsync((claims, _) => Task.FromResult(claims.Claim(claim, Held(api), By("Claire"))), Stop);
        return claim;
    }

    private static Task ValidateAsync(ApiClaimJournal journal, ApiClaim claim) =>
        journal.ValidateAsync(NewId(), (claims, _) => Task.FromResult(claims.Validate(claim, Held(claim.Wanted.Api), Nobody, By("Nadia"))), Stop);

    private static Task<ApiAssignmentDecision?> AssignAsync(RepositoryJournal owners, TeamSpaceId space) => owners.Assignments.RecordAsync(NewId(),
        (held, _) => Task.FromResult(held.Assign(new ApiAssignment(new ApiName("api-stock"), space), [], PartnersRead.None, By("Nadia"))), Stop);

    /// <summary>Whether this answer counted; the other one is refused, and nothing else is let pass.</summary>
    private static async Task<bool> AnsweredAsync(Func<Task> answer)
    {
        try
        {
            await answer();
            return true;
        }
        catch (ApiClaimNotWaitingException)
        {
            return false;
        }
    }

    private string FileOf(string journal) => Path.Combine(folder, ".access", journal + ".jsonl");

    /// <summary>The journals as one replica opens them.</summary>
    private (ApiClaimJournal Claims, RepositoryJournal Owners) Replica(string mode)
    {
        IRepositoryLines repositories = mode == "file" ? new FileRepositoryLines(folder) : new DatabaseRepositoryLines(State());
        IApiClaimLines lines = mode == "file" ? new FileApiClaimLines(folder, repositories.Assignments) : new DatabaseApiClaimLines(State());
        var owners = new RepositoryJournal(repositories, ConfiguredTeamBindings.Of(null, null), told.Add);
        return (new ApiClaimJournal(lines, owners, told.Add), owners);
    }

    private SqliteStateDatabase State() => new(database ??= SqliteSchema.AppliedIn(folder));
}
