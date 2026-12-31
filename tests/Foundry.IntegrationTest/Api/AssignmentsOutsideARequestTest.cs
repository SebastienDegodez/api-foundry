using Foundry.Application.Catalogue;
using Foundry.Application.Proposal;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The retry of the automatic merges runs with no request, so with no person (E4.3): what is hidden from the person who calls (A5.3) must not
/// keep it from reading the assignments that stop a merge (A4.1), those of the private APIs excepted, which stop none.
/// </summary>
public sealed class AssignmentsOutsideARequestTest
{
    [Fact]
    public async Task With_no_person_the_merges_still_read_the_API_assigned_to_a_team()
    {
        using var host = new AssignedHost();

        var assigned = await host.Services.GetRequiredService<IMergeSources>().AssignedAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new TeamSpaceId("payments-team"), assigned.SpaceOf(new ApiName("Payments API")));
    }

    [Fact]
    public async Task With_no_person_the_merges_read_a_private_API_as_one_assigned_to_nobody()
    {
        var payments = new ApiName("Payments API");
        using var host = new AssignedHost();
        await host.Services.GetRequiredService<IApiVisibilityJournalGateway>().RecordAsync(payments, new VisibilityDecisionId(Guid.NewGuid()),
            new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), DateTimeOffset.UnixEpoch)), TestContext.Current.CancellationToken);

        var assigned = await host.Services.GetRequiredService<IMergeSources>().AssignedAsync(TestContext.Current.CancellationToken);

        Assert.Null(assigned.SpaceOf(payments));
    }

    private sealed class AssignedHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["Payments API"] = "payments-team" };
    }
}
