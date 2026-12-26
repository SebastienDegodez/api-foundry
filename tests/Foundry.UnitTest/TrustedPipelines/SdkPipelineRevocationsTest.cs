using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Stores;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.TrustedPipelines;

/// <summary>
/// The SDK repositories whose pipeline is revoked (EP-007): a journal nobody can read is told as a failure of the client generation, which hides none of
/// the others of its pass, and a repository given again keeps its place with who gave it again.
/// </summary>
public sealed class SdkPipelineRevocationsTest : IDisposable
{
    private static readonly SdkRepository Payments = Given("acme-payments", "payments-team/payments-sdk", "Thomas", 20);
    private static readonly SdkRepository Ledger = Given("acme-ledger", "payments-team/ledger-sdk", "Thomas", 21);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-revocations-").FullName;

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_journal_nobody_can_read_is_told_with_every_other_failure_of_the_pass()
    {
        await new FileSdkRepositories(folder).RecordAsync(NewId(), Payments, Stop);
        await new FileSdkRepositories(folder).RecordAsync(NewId(), Ledger, Stop);
        Directory.CreateDirectory(Path.Combine(folder, ".access"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "trusted-pipelines.jsonl"), "{ torn\n", Stop);
        var follow = new FollowSdkContractsUseCase(new FileSdkRepositories(folder), new Sources(Identities()), new FileSdkContractImports(folder, TimeProvider.System), new Nobody());

        // Whichever comes first: the pass changes the order.
        foreach (var pass in new[] { new PassId(new Guid(0, 0, 0, new byte[8])), new PassId(new Guid(1, 0, 0, new byte[8])) })
        {
            var failed = await Assert.ThrowsAsync<AggregateException>(() => follow.HandleAsync(new FollowSdkContractsCommand(pass), Stop));

            Assert.Equal([nameof(SdkPipelineRevocationsUnreadableException), nameof(SdkRepositoryForgeUnavailableException)], failed.InnerExceptions.Select(inner => inner.GetType().Name).Order());
            var unreadable = failed.InnerExceptions.OfType<SdkPipelineRevocationsUnreadableException>().Single();
            Assert.Equal("TrustedPipelinesUnreadable", unreadable.Message);
            Assert.IsType<TrustedPipelinesUnreadableException>(unreadable.InnerException);
        }
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_repository_given_again_keeps_its_place_with_who_gave_it_again_and_when(string mode)
    {
        var store = StoreOf(mode);
        await store.RecordAsync(NewId(), Payments, Stop);
        await store.RecordAsync(NewId(), Ledger, Stop);
        var again = Given("acme-payments", "payments-team/payments-sdk", "Nadia", 25);

        await store.GiveAgainAsync(NewId(), again, Stop);

        Assert.Equal([again, Ledger], (await store.ReadAsync(Stop)).All);
    }

    // The repository of that SDK is another one meanwhile: nothing takes its place.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_repository_that_is_not_the_one_kept_is_not_given_again(string mode)
    {
        var store = StoreOf(mode);
        await store.RecordAsync(NewId(), Payments, Stop);

        await Assert.ThrowsAsync<SdkTargetAlreadyServedException>(() => store.GiveAgainAsync(NewId(), Given("acme-payments", "payments-team/other-sdk", "Nadia", 25), Stop));

        Assert.Equal([Payments], (await store.ReadAsync(Stop)).All);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static SdkRepositoryId NewId() => new(Guid.NewGuid());

    private static SdkRepository Given(string api, string repository, string person, int day) =>
        new SdkRepository(new SdkTarget(new ApiName(api), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, repository)).GivenBy(new SdkGift(person, new DateTimeOffset(2026, 12, day, 9, 0, 0, TimeSpan.Zero)));

    private ISdkRepositoryWriterGateway StoreOf(string mode) => mode == "file" ? new FileSdkRepositories(folder) : new DatabaseSdkRepositories(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)));

    private SdkRepositoriesNotRevoked Identities() => new(
        new ForgeSdkRepositoryIdentities(new FileSdkRepositories(folder), new Dictionary<Forge, ISdkContractForge> { [Forge.GitHub] = new Unasked() }), new FileSdkRepositories(folder),
        new AccessSdkPipelineRevocations(new RevokedSdkPipelines(new PipelineTrustJournal(new FilePipelineTrustLines(folder), _ => { }))));

    /// <summary>A new version of each API: the forge does not answer for acme-ledger.</summary>
    private sealed class Sources(ISdkRepositoryIdentitiesGateway identities) : ISdkContractSources
    {
        public Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult<ApiVersion?>(new ApiVersion("2.4.0"));

        public Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken) => api.Name == Ledger.Target.Api
            ? throw new SdkRepositoryForgeUnavailableException(Forge.GitHub)
            : Task.FromResult<ContractOrigin?>(new ContractOrigin(
                new ContractSource(new RepositoryName(Forge.GitHub, "payments-team/payments-api"), new RepositoryPath("openapi.yaml")), new ContractCommit("3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6")));

        public Task<SdkRepositoryIdentity?> IdentityOfAsync(SdkTarget target, CancellationToken cancellationToken) => identities.ServingAsync(target, cancellationToken);
    }

    private sealed class Unasked : ISdkContractForge
    {
        public Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Nobody : IDomainEventPublisher
    {
        public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
            where TEvent : IDomainEvent => throw new NotSupportedException();
    }
}
