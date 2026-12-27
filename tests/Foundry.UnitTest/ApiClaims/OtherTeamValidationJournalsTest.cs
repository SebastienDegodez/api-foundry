using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ApiClaims;

/// <summary>
/// The journal of the validation by another team (A4.7) and the claims it bounds (A4.8), in the files two replicas share and in the SQLite
/// database of the state: neither the option nor a second claim changes while a person of another team validates, each is seen just before, and
/// a line nobody can read keeps the validations for the administrators.
/// </summary>
public sealed class OtherTeamValidationJournalsTest : IDisposable
{
    private const string Id = "5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11";
    private const string Line = $$"""{"id":"{{Id}}","active":false,"person":"Nadia","at":"2027-01-12T09:00:00Z"}""";

    private static readonly ApiName Stock = new("api-stock");
    private static readonly TeamSpaceId Payments = new("paiements");
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly TeamSpaceId Delivery = new("livraison");
    private static readonly ClaimValidator Lea = new("Léa", new Memberships([Checkout], [Checkout]));
    private static readonly ReadersOnceOwned Nobody = new([], Everyone: false);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-other-team-journal-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_decision_holds_on_the_other_replica_from_the_next_reading_and_the_same_one_again_is_not_recorded(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));

        await DecideAsync(first.Option, active: false);
        await DecideAsync(second.Option, active: false);
        var disabled = await second.Option.ReadAsync(Stop);
        await DecideAsync(second.Option, active: true);
        var enabled = await first.Option.ReadAsync(Stop);

        Assert.False(disabled.IsActive());
        Assert.Equal([new OtherTeamValidationDecision(false, By("Nadia"))], disabled.Journal());
        Assert.True(enabled.IsActive());
        Assert.Equal([true, false], enabled.Journal().Select(decision => decision.Active));
    }

    // At the worst moment: the validation read the option and the claims, and its line is not written yet.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Neither_the_option_nor_another_claim_comes_in_while_another_team_validates(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        var claim = await ClaimedAsync(first.Claims, Payments);
        var cameIn = true;
        Task[] others = [];

        await first.Claims.ValidateAsync(new ApiAssignmentDecisionId(Guid.NewGuid()), async (claims, token) =>
        {
            (await first.Option.ReadAsync(token)).RequireActive();
            var answer = OtherTeamClaims.Of(claims, Lea).Validate(claim, Held, Nobody, By("Léa"));
            others = [Task.Run(() => DecideAsync(second.Option, active: false), Stop), Task.Run(() => ClaimedAsync(second.Claims, Delivery), Stop)];
            cameIn = SpinWait.SpinUntil(() => others.Any(other => other.IsCompleted), TimeSpan.FromMilliseconds(300));
            return answer;
        }, Stop);
        await Task.WhenAll(others);

        Assert.False(cameIn);
        Assert.False((await first.Option.ReadAsync(Stop)).IsActive());
        Assert.Equal(Delivery, Assert.Single((await first.Claims.ReadAsync(Stop)).Waiting(Held)).Change.Claim.Wanted.Space);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_second_claim_made_on_the_other_replica_since_the_reading_keeps_the_choice_for_an_administrator(string mode)
    {
        var (first, second) = (Replica(mode), Replica(mode));
        var claim = await ClaimedAsync(first.Claims, Payments);
        var read = await first.Claims.ReadAsync(Stop);
        Assert.Null(OtherTeamClaims.Of(read, Lea).ObstacleTo(Assert.Single(read.Waiting(Held)), Held, Nobody));
        await ClaimedAsync(second.Claims, Delivery);

        var refused = await Assert.ThrowsAsync<ClaimNotTheirsToValidateException>(() => first.Claims.ValidateAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
            (claims, _) => Task.FromResult(OtherTeamClaims.Of(claims, Lea).Validate(claim, Held, Nobody, By("Léa"))), Stop));

        Assert.Equal(ClaimObstacle.SeveralTeamsClaim, refused.Obstacle);
        Assert.Equal(2, (await second.Claims.ReadAsync(Stop)).Waiting(Held).Count);
    }

    [Theory]
    [InlineData("{ torn }")]
    [InlineData("null")]
    [InlineData("""{"id":"1","person":"Nadia","at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"1","active":false,"at":"2027-01-12T09:00:00Z"}""")]
    [InlineData("""{"id":"1","active":false,"person":"Nadia"}""")]
    [InlineData("""{"id":"1","active":false,"person":"Nadia","at":"yesterday"}""")]
    public async Task A_line_nobody_can_read_is_never_skipped_and_the_operator_is_told_once_until_it_is_repaired(string damage)
    {
        var option = Replica("file").Option;
        await option.RecordAsync(new OtherTeamValidationDecisionId(Guid.Parse(Id)), held => held.Decide(false, By("Nadia")), Stop);
        var file = Path.Combine(folder, ".access", "other-team-validation.jsonl");
        Assert.Equal(Line + "\n", await File.ReadAllTextAsync(file, Stop));

        for (var time = 1; time <= 2; time++)
        {
            await File.WriteAllTextAsync(file, damage + "\n", Stop);
            await Assert.ThrowsAsync<OtherTeamValidationUnreadableException>(() => option.ReadAsync(Stop));
            await Assert.ThrowsAsync<OtherTeamValidationUnreadableException>(() => DecideAsync(option, active: true));
            Assert.Equal(damage + "\n", await File.ReadAllTextAsync(file, Stop));
            Assert.Equal(time, told.Count);
            await File.WriteAllTextAsync(file, Line + "\n", Stop);
            Assert.False((await option.ReadAsync(Stop)).IsActive());
        }
    }

    // Cut anywhere, its end of line alone excepted: what was « disabled » must not read as if nothing had been decided.
    [Theory]
    [InlineData(3)]
    [InlineData(80)]
    public async Task A_last_line_cut_short_is_refused_and_left_as_it_is(int lost)
    {
        var option = Replica("file").Option;
        await DecideAsync(option, active: false);
        var file = Path.Combine(folder, ".access", "other-team-validation.jsonl");
        var whole = await File.ReadAllTextAsync(file, Stop);
        await File.WriteAllTextAsync(file, whole[..^lost], Stop);

        await Assert.ThrowsAsync<OtherTeamValidationUnreadableException>(() => option.ReadAsync(Stop));
        await Assert.ThrowsAsync<OtherTeamValidationUnreadableException>(() => DecideAsync(option, active: true));

        Assert.Equal(whole[..^lost], await File.ReadAllTextAsync(file, Stop));
        Assert.Single(told);
        await File.WriteAllTextAsync(file, whole[..^1], Stop);
        Assert.False((await option.ReadAsync(Stop)).IsActive());
    }

    // The case of a login changes with the provider; the name of somebody else does not stop anyone.
    [Theory]
    [InlineData("Claire", ClaimObstacle.ClaimMadeByThemselves)]
    [InlineData("CLAIRE", ClaimObstacle.ClaimMadeByThemselves)]
    [InlineData("Léa", null)]
    public async Task Who_made_the_claim_does_not_validate_it_from_another_space(string person, ClaimObstacle? obstacle)
    {
        var claims = Replica("file").Claims;
        await ClaimedAsync(claims, Payments);

        var read = await claims.ReadAsync(Stop);

        Assert.Equal(obstacle, OtherTeamClaims.Of(read, Lea with { Person = person }).ObstacleTo(Assert.Single(read.Waiting(Held)), Held, Nobody));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static ApiProvenances Held { get; } = new([new ApiProvenance(new ApiOwnership(new ApiIdentity(Stock, new ApiVersion("1.4.0")), ApiOwner.Common()),
        [new RepositoryName(Forge.GitHub, "acme/stock-api")])], new HashSet<ApiName>());

    private static ApiAssignmentTrace By(string person) => new(person, new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private static Task DecideAsync(OtherTeamValidationJournal option, bool active) =>
        option.RecordAsync(new OtherTeamValidationDecisionId(Guid.NewGuid()), held => held.Decide(active, By("Nadia")), Stop);

    private static async Task<ApiClaim> ClaimedAsync(ApiClaimJournal claims, TeamSpaceId space)
    {
        var claim = new ApiClaim(new ApiClaimId(Guid.NewGuid()), new ApiAssignment(Stock, space));
        await claims.RecordAsync((held, _) => Task.FromResult(held.Claim(claim, Held, By("Claire"))), Stop);
        return claim;
    }

    /// <summary>The journals as one replica opens them.</summary>
    private (ApiClaimJournal Claims, OtherTeamValidationJournal Option) Replica(string mode)
    {
        var files = mode == "file";
        IRepositoryLines repositories = files ? new FileRepositoryLines(folder) : new DatabaseRepositoryLines(State());
        IApiClaimLines claims = files ? new FileApiClaimLines(folder, repositories.Assignments) : new DatabaseApiClaimLines(State());
        IOtherTeamValidationLines option = files ? new FileOtherTeamValidationLines(folder) : new DatabaseOtherTeamValidationLines(State());
        return (new ApiClaimJournal(claims, new RepositoryJournal(repositories, ConfiguredTeamBindings.Of(null, null), told.Add), told.Add), new OtherTeamValidationJournal(option, told.Add));
    }

    private SqliteStateDatabase State() => new(database ??= SqliteSchema.AppliedIn(folder));
}
