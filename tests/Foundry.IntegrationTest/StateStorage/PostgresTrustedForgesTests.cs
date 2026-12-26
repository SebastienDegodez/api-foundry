using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The trusted forges (EP-007) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project: of two administrators at
/// once one declares an organisation, and a withdrawal counts on every replica from the next reading on.
/// </summary>
public sealed class PostgresTrustedForgesTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly ForgeOrganisationId Contoso = ForgeOrganisationId.Read("7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913")!;

    [Fact]
    public async Task Of_two_administrators_at_once_on_two_replicas_one_declares_then_a_withdrawal_counts_on_both()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IForgeTrustJournalGateway[] replicas = [first.GetRequiredService<IForgeTrustJournalGateway>(), second.GetRequiredService<IForgeTrustJournalGateway>()];

        var refusals = await Task.WhenAll(replicas.Concat(replicas).Select(replica => Record.ExceptionAsync(() =>
            replica.RecordAsync(NewId(), forges => forges.Declare(new ForgeOrganisation(Contoso, ForgeOrganisationName.Named("contoso")!), By("Thomas", 12)), Stop)).AsTask()));
        var trusted = await replicas[1].ReadAsync(Stop);
        await replicas[1].RecordAsync(NewId(), forges => forges.Withdraw(Contoso, By("Nadia", 15)), Stop);
        var after = await replicas[0].ReadAsync(Stop);

        Assert.Equal(3, refusals.Count(refusal => refusal is ForgeOrganisationAlreadyDeclaredException));
        Assert.Equal(1, refusals.Count(refusal => refusal is null));
        Assert.Equal(Contoso, Assert.Single(trusted.InForce()).Change.Organisation.Id);
        Assert.Empty(after.InForce());
        Assert.Equal(["Nadia", "Thomas"], after.Journal().Select(decision => decision.Trace.Person));
    }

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
