using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The trusted pipelines (EP-007) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project: of two persons at
/// once one authorises a pipeline, and a revocation counts on every replica from the next reading on.
/// </summary>
public sealed class PostgresTrustedPipelinesTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly PipelineAccess Docs = new(new ApiName("acme-payments"), new RepositoryName(Forge.GitHub, "payments-team/acme-payments-docs"));
    private static readonly PipelineGrant Grant = new(new ForgeRepositoryId("101", "7"), new TeamSpaceId("payments-team"));

    [Fact]
    public async Task Of_two_persons_at_once_on_two_replicas_one_authorises_then_a_revocation_counts_on_both()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IPipelineTrustJournalGateway[] replicas = [first.GetRequiredService<IPipelineTrustJournalGateway>(), second.GetRequiredService<IPipelineTrustJournalGateway>()];

        var refusals = await Task.WhenAll(replicas.Concat(replicas).Select(replica => Record.ExceptionAsync(() =>
            replica.RecordAsync(NewId(), held => held.Authorise(Docs, Grant, By("Inès", 12)), Stop)).AsTask()));
        var trusted = await replicas[1].ReadAsync(Stop);
        await replicas[1].RecordAsync(NewId(), held => held.Revoke(Docs, By("Thomas", 15)), Stop);
        var after = await replicas[0].ReadAsync(Stop);

        Assert.Equal(3, refusals.Count(refusal => refusal is PipelineAlreadyAuthorisedException));
        Assert.Equal(1, refusals.Count(refusal => refusal is null));
        Assert.Equal(new TrustedPipeline(Docs, new PipelineOrigin(By("Inès", 12), Grant)), Assert.Single(trusted.InForce()));
        Assert.Empty(after.InForce());
        Assert.Equal(["Thomas", "Inès"], after.Journal().Select(decision => decision.Trace.Person));
    }

    [Fact]
    public async Task An_SDK_repository_given_again_says_who_gave_it_again_on_every_replica()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = new PostgresStateDatabase(postgres.SecretOf(database));
        await using var second = new PostgresStateDatabase(postgres.SecretOf(database));
        await new DatabaseSdkRepositories(first).RecordAsync(new SdkRepositoryId(Guid.NewGuid()), Sdk("Thomas", 12), Stop);

        await new DatabaseSdkRepositories(second).GiveAgainAsync(new SdkRepositoryId(Guid.NewGuid()), Sdk("Nadia", 15), Stop);

        Assert.Equal([Sdk("Nadia", 15)], (await new DatabaseSdkRepositories(first).ReadAsync(Stop)).All);
    }

    private static SdkRepository Sdk(string person, int day) =>
        new SdkRepository(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet"))
            .GivenBy(new SdkGift(person, new DateTimeOffset(2027, 1, day, 9, 0, 0, TimeSpan.Zero)));

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static RoleTrace By(string person, int day) => new(person, new DateTimeOffset(2027, 1, day, 9, 0, 0, TimeSpan.Zero));

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddAccessModule(configuration).BuildServiceProvider();
    }
}
