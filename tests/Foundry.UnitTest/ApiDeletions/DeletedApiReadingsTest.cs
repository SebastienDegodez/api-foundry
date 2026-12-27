using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ContractAudits;

namespace Foundry.UnitTest.ApiDeletions;

/// <summary>
/// What the other contexts read of an API deleted from the catalogue (A2.9), over the ports the modules compose: nothing while it is
/// deleted, all of it again once it is restored, and no answer at all while the journal cannot be read. What keeps the API to its team
/// still holds meanwhile.
/// </summary>
public sealed class DeletedApiReadingsTest : IAsyncLifetime
{
    private static readonly ApiIdentity Legacy = ApiIdentity.Of("api-legacy", "2.0.0");
    private static readonly TeamSpaceId Payments = new("paiements");
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly SdkTarget Sdk = new(Legacy.Name, ClientLanguage.CSharp);

    /// <summary>What each reading knows of the API: true when it tells of it.</summary>
    private static readonly Dictionary<string, Func<CatalogueOfTheModules, Task<bool>>> Readings = new()
    {
        ["the catalogue"] = async host => (await host.Port<IKeptCatalogueGateway>().ReadAsync(Stop))!.Entries.Named(Legacy.Name) is not null,
        ["whether a person sees it"] = host => host.Port<ISeenApis>().SeesAsync(Legacy.Name, [Payments], Stop),
        ["the APIs of its team"] = async host => (await host.Port<ITeamSpaceApis>().OwnedByAsync(Payments, [Payments], Stop)).Contains(Legacy.Name),
        ["the rights given on it"] = async host => !(await host.Port<ITeamSpaceApis>().HiddenFromAsync([Payments], Stop)).Contains(Legacy.Name),
        ["the APIs to assign"] = async host => (await host.Port<IAssignableApis>().ReadAsync([Payments], Stop)).Apis.Any(api => api.Api.Name == Legacy.Name),
        ["the assignments decided"] = async host => !(await host.Port<IAssignableApis>().ReadAsync([Payments], Stop)).Hidden.Contains(Legacy.Name),
        ["the claims on it"] = async host => (await host.Port<IApiClaimJournalGateway>().ReadAsync(Stop)).Waiting(WithoutOwner).Count == 1,
        ["the APIs imported"] = async host => (await Contracts(host).ImportedApisAsync(Stop)).Any(api => api.Api == Legacy),
        ["the APIs served"] = async host => (await Contracts(host).ServedApisAsync(Stop)).Any(api => api.Api == Legacy),
        ["its contract in Microcks"] = async host => await Contracts(host).ContractOfAsync(Legacy, Stop) is not null,
        ["its service in Microcks"] = async host => await ((IMicrocksServicesGateway)Contracts(host)).ServiceOfAsync(Legacy, Stop) is not null,
        ["its audits"] = async host => (await host.Port<IOwnedAuditSources>().KeptAsync(Payments, Stop)).Audits.Count == 1,
        ["its notices"] = async host => (await host.Port<IKeptConsumerNoticesGateway>().NoticesOfAsync(Checkout, Stop)).Any(),
        ["its SDK repository"] = async host => (await new SdkRepositoriesWithoutDeleted(new Known(), host.Port<IDeletedApis>()).ReadAsync(Stop)).Of(Legacy.Name).Count == 1,
        ["the CI of its SDK"] = async host => await new SdkRepositoriesOfOwnedApis(new Known(),
            new UnownedOrDeletedApis(host.Port<IUnownedApis>(), host.Port<IDeletedApis>())).ServingAsync(Sdk, Stop) is not null,
    };

    private readonly CatalogueOfTheModules host = new(SignedInUser.MemberOf(Payments.Value));

    public static TheoryData<string> Read => [.. Readings.Keys];

    public async ValueTask InitializeAsync()
    {
        host.Holds("api-legacy", "2.0.0", "acme/paiements-api");
        await host.ReadsMicrocksAsync(1);
        var claim = new ApiClaim(new ApiClaimId(Guid.NewGuid()), new ApiAssignment(Legacy.Name, Checkout));
        await host.Port<IApiClaimJournalGateway>().RecordAsync((claims, _) => Task.FromResult(claims.Claim(claim, WithoutOwner, new ApiAssignmentTrace("Karim", host.Clock.Now))), Stop);
        await host.Port<IContractAuditsGateway>().ReplaceAsync(Payments, SourceKind.Microcks, null, [new ContractAudited(
            new AuditContractUseCase(new Outlined(), Ruleset.Foundry()).Audit(new Domain.Contract.ContractOrigin(SourceKind.Microcks, "api-legacy.yaml"), "contract"), host.Clock.Now)], Stop);
        await host.Port<IConsumerNoticesGateway>().AddAsync(Checkout, new ConsumerNotice(
            new NoticeHeading(new NoticedVersion(new VersionProposal(Legacy.Name, new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/paiements-api"), new PullRequestNumber(12))), new ComparedVersions(Legacy.Version, new ApiVersion("3.0.0"))), host.Clock.Now), NoticedOperations.Of([])), Stop);
    }

    public ValueTask DisposeAsync()
    {
        host.Dispose();
        return ValueTask.CompletedTask;
    }

    [Theory]
    [MemberData(nameof(Read))]
    public async Task Nothing_is_read_of_a_deleted_API_and_all_of_it_once_it_is_restored(string reading)
    {
        Assert.True(await Readings[reading](host));

        await DeleteAsync();
        Assert.False(await Readings[reading](host));

        await RecordAsync(held => held.Restore(Legacy.Name, null, new OutsideReaders([], []), ByNadia));
        Assert.True(await Readings[reading](host));
    }

    [Theory]
    [MemberData(nameof(Read))]
    public async Task Nothing_is_answered_while_nobody_can_tell_what_is_deleted(string reading)
    {
        await DeleteAsync();
        await File.AppendAllTextAsync(host.DeletionJournal, "{ torn\n", Stop);

        await Assert.ThrowsAsync<DeletedApisUnreadableException>(() => Readings[reading](host));
    }

    [Fact]
    public async Task A_claim_on_a_deleted_API_is_not_answered()
    {
        var claims = host.Port<IApiClaimJournalGateway>();
        var waiting = Assert.Single((await claims.ReadAsync(Stop)).Waiting(WithoutOwner)).Change.Claim;
        await DeleteAsync();

        await Assert.ThrowsAsync<ApiClaimNotWaitingException>(() => claims.RecordAsync((held, _) => Task.FromResult(held.Refuse(waiting.Id, WithoutOwner, Trace)), Stop));
        await Assert.ThrowsAsync<ApiClaimNotWaitingException>(() => claims.ValidateAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
            (held, _) => Task.FromResult(held.Validate(waiting, WithoutOwner, new ConfirmedPartners([], PartnersRead.None), Trace)), Stop));
    }

    [Fact]
    public async Task Another_team_still_does_not_change_the_contract_of_a_deleted_API()
    {
        var contract = (await Contracts(host).ContractOfAsync(Legacy, Stop))!;
        await DeleteAsync();

        await host.Port<IContractOwners>().RequireChangeOfAsync(Payments, contract, Stop);
        await Assert.ThrowsAnyAsync<Exception>(async () => await host.Port<IContractOwners>().RequireChangeOfAsync(Checkout, contract, Stop));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task No_replay_is_written_for_a_deleted_API_nor_while_nobody_can_tell(bool unreadable)
    {
        var examples = new ReplayExamplesWithoutDeleted(new NoExample(), host.Port<IDeletedApis>());
        Assert.Empty(await examples.ExamplesOfAsync(Legacy, Stop));

        await DeleteAsync();
        await File.AppendAllTextAsync(host.DeletionJournal, unreadable ? "{ torn\n" : string.Empty, Stop);

        await Assert.ThrowsAsync<CatalogueMicrocksUnavailableException>(async () => await examples.ExamplesOfAsync(Legacy, Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static ApiDeletionTrace ByNadia => new("Nadia", new DateTimeOffset(2027, 2, 3, 9, 0, 0, TimeSpan.Zero));

    private static ApiAssignmentTrace Trace => new("Nadia", new DateTimeOffset(2027, 2, 3, 9, 0, 0, TimeSpan.Zero));

    private static ApiProvenances WithoutOwner => new([new ApiProvenance(new ApiOwnership(Legacy, ApiOwner.Common()), [])], new HashSet<ApiName>());

    private static IMicrocksContractsGateway Contracts(CatalogueOfTheModules host) => host.Port<IMicrocksContractsGateway>();

    private Task DeleteAsync() => RecordAsync(held => held.Delete(Legacy.Name, ApiOwner.Of([Payments]), new OutsideReaders([], []), ByNadia));

    private Task RecordAsync(Func<Domain.Catalogue.ApiDeletions, ApiDeletionDecision> decide) =>
        host.Port<IApiDeletionJournalGateway>().RecordAsync(new ApiDeletionDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(decide(held)), Stop);

    private sealed class Known : ISdkRepositoryIdentitiesGateway, ISdkRepositoriesGateway
    {
        public Task<SdkRepositories> ReadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new SdkRepositories([new SdkRepository(Sdk, new RepositoryName(Forge.GitHub, "acme/paiements-sdk"))]));

        public Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken) => Task.FromResult<SdkRepositoryIdentity?>(new SdkRepositoryIdentity("812734", "main"));
    }

    private sealed class NoExample : IReplayExamplesGateway
    {
        public ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken) => new(Array.Empty<ReplayableExample>());
    }

    private sealed class Outlined : IContractOutlines
    {
        public ContractOutline Outline(string content) => ContractFixtures.Empty("api-legacy", "2.0.0");
    }
}
