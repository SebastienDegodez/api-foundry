using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;
using Foundry.IntegrationTest.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The claims on the APIs (A4.4, A4.5) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project: of
/// two answers given at once on two replicas one counts and the owner agrees with it, and an API assigned directly at the same moment ends
/// where the administrator assigned it. Through the HTTP API, the journeys of the other storage modes.
/// </summary>
public sealed class PostgresApiClaimsTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private const int Rounds = 10;

    private static readonly TeamSpaceId Payments = new("paiements");
    private static readonly TeamSpaceId Checkout = new("checkout");

    [Theory]
    [InlineData("refusal")]
    [InlineData("withdrawal")]
    public async Task Of_a_validation_and_a_refusal_or_a_withdrawal_at_once_on_two_replicas_one_counts(string other)
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        for (var round = 0; round < Rounds; round++)
        {
            var claim = await ClaimedAsync(first, new ApiName($"api-{round}"), Payments);

            var answers = await Task.WhenAll(
                AnsweredAsync(() => ValidateAsync(first, claim)),
                AnsweredAsync(() => ClaimsOf(second).RecordAsync((claims, _) => Task.FromResult(other == "refusal"
                    ? claims.Refuse(claim.Id, Held(claim), By("Nadia"))
                    : claims.Withdraw(claim.Id, [Payments], Held(claim), By("Claire"))), Stop)));

            Assert.Single(answers, answered => answered);
            Assert.Equal(answers[0] ? Payments : null, await SpaceOfAsync(second, claim));
            Assert.Empty((await ClaimsOf(second).ReadAsync(Stop)).Waiting(Held(claim)));
        }
    }

    [Fact]
    public async Task Of_two_claims_validated_at_once_on_two_replicas_one_gives_the_API()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        for (var round = 0; round < Rounds; round++)
        {
            var api = new ApiName($"api-{round}");
            var (ours, theirs) = (await ClaimedAsync(first, api, Payments), await ClaimedAsync(second, api, Checkout));

            var answers = await Task.WhenAll(AnsweredAsync(() => ValidateAsync(first, ours)), AnsweredAsync(() => ValidateAsync(second, theirs)));

            Assert.Single(answers, answered => answered);
            Assert.Equal(answers[0] ? Payments : Checkout, await SpaceOfAsync(first, ours));
        }
    }

    // At the worst moment: the validation was decided from an API without owner, and its line is not written yet.
    [Fact]
    public async Task An_API_assigned_directly_while_a_claim_is_validated_ends_where_the_administrator_assigned_it()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        var claim = await ClaimedAsync(first, new ApiName("api-stock"), Payments);
        var directly = Task.CompletedTask;

        await ClaimsOf(first).ValidateAsync(NewId(), (claims, _) =>
        {
            var answer = claims.Validate(claim, Held(claim), Nobody, By("Nadia"));
            directly = Task.Run(() => second.GetRequiredService<IAssignmentJournalGateway>().RecordAsync(NewId(),
                (held, _) => Task.FromResult(held.Assign(claim.Wanted with { Space = Checkout }, [], Nobody.Read, By("Nadia"))), Stop), Stop);
            SpinWait.SpinUntil(() => directly.IsCompleted, TimeSpan.FromSeconds(1));
            return Task.FromResult(answer);
        }, Stop);
        await directly;

        Assert.Equal(Checkout, await SpaceOfAsync(first, claim));
    }

    [Fact]
    public async Task Of_the_same_claim_made_at_once_on_two_replicas_one_waits()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        ServiceProvider[] replicas = [first, second, first, second];

        var refusals = await Task.WhenAll(replicas.Select(async replica => await Record.ExceptionAsync(() => ClaimedAsync(replica, new ApiName("api-stock"), Payments))));

        Assert.Single(refusals, refusal => refusal is null);
        Assert.Equal(3, refusals.Count(refusal => refusal is ApiClaimAlreadyWaitingException));
    }

    [Fact]
    public Task Of_two_spaces_that_claim_an_API_the_one_validated_owns_it() => OnAReplicaAsync(replica => replica.ValidateOneOfTwoAsync());

    [Fact]
    public Task A_claim_refused_then_one_taken_back_may_be_made_again() => OnAReplicaAsync(replica => replica.RefuseThenWithdrawAsync());

    [Fact]
    public Task The_partners_the_API_is_open_to_are_confirmed_before_it_is_given() => OnAReplicaAsync(replica => replica.AskAboutThePartnersOfAClaimAsync());

    // At the worst moment: a person of another team was let validate, and their line is not written yet. What another replica decides meanwhile waits.
    [Theory]
    [InlineData("a second claim")]
    [InlineData("the option disabled")]
    public async Task Nothing_comes_between_what_another_team_reads_and_what_it_validates(string other)
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        var claim = await ClaimedAsync(first, new ApiName("api-stock"), Payments);
        var meanwhile = Task.CompletedTask;
        var settled = true;

        await ClaimsOf(first).ValidateAsync(NewId(), async (claims, token) =>
        {
            (await OptionOf(first).ReadAsync(token)).RequireActive();
            var answer = OtherTeamClaims.Of(claims, OfCheckout).Validate(claim, Held(claim), NobodyOutside, By("Paul"));
            meanwhile = Task.Run(() => other == "a second claim" ? ClaimedAsync(second, claim.Wanted.Api, new TeamSpaceId("livraison")) : DisableAsync(second), Stop);
            settled = SpinWait.SpinUntil(() => meanwhile.IsCompleted, TimeSpan.FromSeconds(1));
            return answer;
        }, Stop);
        await Record.ExceptionAsync(() => meanwhile);

        Assert.False(settled);
        Assert.Equal(Payments, await SpaceOfAsync(first, claim));
    }

    // Both ways round: whichever comes first, an API validated by another team was claimed once, and the option was active.
    [Fact]
    public async Task Of_a_validation_by_another_team_and_a_second_claim_at_once_the_validation_never_ignores_it()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        for (var round = 0; round < Rounds; round++)
        {
            var claim = await ClaimedAsync(first, new ApiName($"api-{round}"), Payments);

            var answers = await Task.WhenAll(
                Record.ExceptionAsync(() => ClaimsOf(first).ValidateAsync(NewId(), (claims, _) =>
                    Task.FromResult(OtherTeamClaims.Of(claims, OfCheckout).Validate(claim, Held(claim), NobodyOutside, By("Paul"))), Stop)).AsTask(),
                Record.ExceptionAsync(() => ClaimedAsync(second, claim.Wanted.Api, new TeamSpaceId("livraison"))).AsTask());

            Assert.True(answers[0] is null or ClaimNotTheirsToValidateException);
            Assert.Equal(answers[0] is null ? Payments : null, await SpaceOfAsync(second, claim));
        }
    }

    [Fact]
    public Task A_person_of_another_team_validates_and_nobody_of_the_claiming_team_does() => OnAReplicaAsync(replica => replica.ValidateByAnotherTeamAsync());

    [Fact]
    public Task Several_claims_are_kept_for_the_administrator() => OnAReplicaAsync(replica => replica.KeepSeveralClaimsForTheAdministratorAsync());

    [Fact]
    public Task Once_disabled_nothing_is_listed_nor_accepted() => OnAReplicaAsync(replica => replica.DisableAsync());

    /// <summary>A journey through the HTTP API of a replica whose state is in a database of its own.</summary>
    private async Task OnAReplicaAsync(Func<AssignmentsReplica, Task> journey)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-postgresql-claims-");
        await using (var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string>
        {
            ["foundry.storage.mode"] = "postgresql",
            ["foundry.storage.postgresql.connection-path"] = postgres.SecretOf(await postgres.AppliedDatabaseAsync()),
        }))
        {
            await replica.SeedClaimsAsync();
            await journey(replica);
        }

        folder.Delete(recursive: true);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static ConfirmedPartners Nobody => new([], new PartnersRead([]));

    /// <summary>A Contributor of checkout alone.</summary>
    private static ClaimValidator OfCheckout => new("Paul", new Memberships([Checkout], [Checkout]));

    private static ReadersOnceOwned NobodyOutside => new([], Everyone: false);

    private static IOtherTeamValidationJournalGateway OptionOf(ServiceProvider replica) => replica.GetRequiredService<IOtherTeamValidationJournalGateway>();

    private static Task DisableAsync(ServiceProvider replica) => OptionOf(replica).RecordAsync(new OtherTeamValidationDecisionId(Guid.NewGuid()), held => held.Decide(false, By("Nadia")), Stop);

    private static ApiAssignmentDecisionId NewId() => new(Guid.NewGuid());

    private static ApiAssignmentTrace By(string person) => new(person, new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private static IApiClaimJournalGateway ClaimsOf(ServiceProvider replica) => replica.GetRequiredService<IApiClaimJournalGateway>();

    /// <summary>The API of this claim as the last pass read it: without owner.</summary>
    private static ApiProvenances Held(ApiClaim claim) => new([new ApiProvenance(new ApiOwnership(new ApiIdentity(claim.Wanted.Api, new ApiVersion("1.4.0")), ApiOwner.Common()),
        [new RepositoryName(Forge.GitHub, "acme/stock-api")])], new HashSet<ApiName>());

    private static async Task<ApiClaim> ClaimedAsync(ServiceProvider replica, ApiName api, TeamSpaceId space)
    {
        var claim = new ApiClaim(new ApiClaimId(Guid.NewGuid()), new ApiAssignment(api, space));
        await ClaimsOf(replica).RecordAsync((claims, _) => Task.FromResult(claims.Claim(claim, Held(claim), By("Claire"))), Stop);
        return claim;
    }

    private static Task ValidateAsync(ServiceProvider replica, ApiClaim claim) =>
        ClaimsOf(replica).ValidateAsync(NewId(), (claims, _) => Task.FromResult(claims.Validate(claim, Held(claim), Nobody, By("Nadia"))), Stop);

    private static async Task<TeamSpaceId?> SpaceOfAsync(ServiceProvider replica, ApiClaim claim) =>
        (await replica.GetRequiredService<IKeptAssignmentsGateway>().ReadAsync(Stop)).InForce().SpaceOf(claim.Wanted.Api);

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

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddTeamSpaceModule(configuration).BuildServiceProvider();
    }
}
