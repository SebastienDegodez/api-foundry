using System.Security.Claims;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The calls asked with an idempotency key in the PostgreSQL database every replica shares, its schema applied from the chart's schema
/// project: of calls that start at once on two replicas one alone takes the key, and its answer reads back on the other.
/// </summary>
public sealed class PostgresRepeatableCallsTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly RepeatableCallId Id = new(new string('a', 64));
    private static readonly CallPrint Print = new("print");

    [Fact]
    public async Task One_call_alone_takes_a_key_and_its_answer_reads_back_until_its_time_is_over()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IRepeatableCallRepository[] replicas = [first.GetRequiredService<IRepeatableCallRepository>(), second.GetRequiredService<IRepeatableCallRepository>()];
        var started = RepeatableCall.Started(Id, Print);

        var starts = await Task.WhenAll(Enumerable.Range(0, 20).Select(async rank => await Record.ExceptionAsync(() => replicas[rank % 2].AddAsync(started, In(1), Stop))));
        await replicas[0].SaveAsync(new RepeatableCall(Id, new CallRecord(Print, CallAnswer.Of("{\"é\":\"\\u0000\"}"))), In(1), Stop);
        var kept = await replicas[1].FindAsync(Id, Stop);
        await replicas[0].SaveAsync(started, In(-1), Stop);
        var over = await replicas[1].FindAsync(Id, Stop);
        await replicas[1].AddAsync(started, In(1), Stop);
        await replicas[0].RemoveAsync(Id, Stop);

        Assert.Single(starts, start => start is null);
        Assert.Equal(19, starts.OfType<FirstCallRunningException>().Count());
        Assert.Equal(new CallRecord(Print, CallAnswer.Of("{\"é\":\"\\u0000\"}")), kept!.Record);
        Assert.Null(over);
        Assert.Null(await replicas[1].FindAsync(Id, Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static DateTimeOffset In(int hours) => DateTimeOffset.UtcNow.AddHours(hours);

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddAccessModule(configuration).AddPersonalTokensModule(configuration, _ => new ClaimsPrincipal(), _ => null).BuildServiceProvider();
    }
}
