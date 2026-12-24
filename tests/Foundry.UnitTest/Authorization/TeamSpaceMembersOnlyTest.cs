using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.FirstLaunch;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;

namespace Foundry.UnitTest.Authorization;

/// <summary>
/// The use cases whose feature speaks of one team alone: each refuses a user who may not read or change the team space it is
/// given, without counting on the API (src/AGENTS.md section 11).
/// </summary>
public sealed class TeamSpaceMembersOnlyTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly SignedInUser Stranger = SignedInUser.MemberOf("checkout-team");

    [Fact]
    public async Task TheFirstLaunchIsReadByAMemberOnly()
    {
        var setups = new InMemoryTeamSetups();

        await Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => new RetrieveTeamSetupUseCase(setups, Stranger).RetrieveAsync(Payments, Token));
        Assert.NotNull(await new RetrieveTeamSetupUseCase(setups, SignedInUser.ReaderOf(Payments.Value)).RetrieveAsync(Payments, Token));
    }

    [Fact]
    public async Task TheTrafficReceptionIsReadByAMemberOnly()
    {
        var traffic = new InMemoryTraffic();

        await Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => Reception(traffic, Stranger));
        Assert.NotNull(await Reception(traffic, SignedInUser.ReaderOf(Payments.Value)));
    }

    [Fact]
    public async Task AProposalIsSubmittedByWhoMayChangeItsApi()
    {
        var proposals = new InMemoryProposalRepository();

        await Assert.ThrowsAsync<NotATeamSpaceMemberException>(() => Submit(proposals, Stranger));
        await Assert.ThrowsAsync<ReaderMayNotChangeException>(() => Submit(proposals, SignedInUser.ReaderOf(Payments.Value)));
        await Assert.ThrowsAsync<ReaderMayNotChangeException>(() => Submit(proposals, SignedInUser.ReaderGiven(new ApiName("Order API"), Payments.Value)));
        Assert.Null(proposals.Find(Pastry, Payments));

        await Submit(proposals, SignedInUser.ReaderGiven(new ApiName("API Pastry"), Payments.Value));
        Assert.NotNull(proposals.Find(Pastry, Payments));
    }

    private static readonly ProposalId Pastry = new("api-pastry-2.0");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task<TrafficReceptionSummaryViewModel> Reception(InMemoryTraffic traffic, SignedInUser user) =>
        new SummarizeTrafficReceptionUseCase(traffic, traffic, traffic, traffic, user).SummarizeAsync(Payments, Token).AsTask();

    private static Task Submit(InMemoryProposalRepository proposals, SignedInUser user) => new SubmitProposalUseCase(proposals, user).HandleAsync(
        new SubmitProposalCommand(Pastry, Payments, "API Pastry", "2.0", "api-pastry-2.0", [new SubmittedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples\n")],
            [new ReviewItemDraft(new OperationKey("GET /pastry"), "One pastry", "nominal")], [], [], [], null), Token);
}
