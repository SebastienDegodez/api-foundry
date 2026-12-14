using System.Net;
using Foundry.Application.Proposal;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The time of a decision in the journal (E1.13), as <c>Instant.toString</c> writes it: UTC, <c>Z</c>, the seconds always,
/// the fraction in groups of three digits only as long as it needs. The decisions are taken on a clock the test sets.
/// </summary>
public sealed class DecisionTimesApiTest(DecisionTimesApiTest.SetClockHost host) : IClassFixture<DecisionTimesApiTest.SetClockHost>
{
    [Theory]
    [InlineData(0, "2026-03-14T09:30:00Z")]
    [InlineData(1_200_000, "2026-03-14T09:30:00.120Z")]
    [InlineData(1_234_560, "2026-03-14T09:30:00.123456Z")]
    [InlineData(1_234_567, "2026-03-14T09:30:00.123456700Z")]
    public async Task A_decision_time_reads_with_as_many_fraction_digits_as_it_needs(long ticks, string expected)
    {
        host.Clock.At = new DateTimeOffset(2026, 3, 14, 10, 30, 0, TimeSpan.FromHours(1)).AddTicks(ticks);
        var id = await Proposals.Seed(host.Services);
        using var client = host.CreateClient();
        await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, $"/api/proposals/{id}/items/accept",
            json: new { operation = Proposals.Operation, itemName = Proposals.Nominal }));

        var (status, journal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, $"/api/decisions?proposal={id}"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(expected, Assert.Single(journal.GetProperty("entries").EnumerateArray()).GetProperty("decidedAt").GetString());
    }

    /// <summary>An Api host whose decisions are taken at the time the test sets.</summary>
    public sealed class SetClockHost : FoundryHost
    {
        internal SetClock Clock { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IDecisionClock>(Clock)));
        }
    }

    /// <summary>The decision clock, at the time the test sets.</summary>
    internal sealed class SetClock : IDecisionClock
    {
        public DateTimeOffset At { get; set; }

        public DateTimeOffset Now() => At;
    }
}
