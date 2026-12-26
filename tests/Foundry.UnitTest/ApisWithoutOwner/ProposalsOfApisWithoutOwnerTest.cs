using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ApisWithoutOwner;

/// <summary>
/// A proposal opened before its API lost its owner (A4.2): its team still refuses it, and nobody accepts, corrects, approves nor sends it.
/// Refused before anything else is read, the absent ports would fail. The automatic merge is in automatic-merge.feature.
/// </summary>
public sealed class ProposalsOfApisWithoutOwnerTest
{
    private static readonly TeamSpaceId Checkout = new("checkout");
    private static readonly ProposalId Opened = new("stock-1");
    private static readonly ReviewItemKey Example = new(new OperationKey("POST /stock"), new ItemName("reservation"));
    private static readonly Reviewer Karim = new("Karim");

    private static readonly Dictionary<string, Func<IProposalAccess, Task>> Changes = new()
    {
        ["acceptance"] = access => new AcceptItemUseCase(access, null!, null!, new FixedDecisionClock()).HandleAsync(new AcceptItemCommand(Opened, Checkout, Example, Karim), Token),
        ["correction"] = access => new CorrectItemUseCase(access, null!, null!, null!, null!).HandleAsync(new CorrectItemCommand(Opened, Checkout, Example, Karim, null!), Token),
        ["approval"] = access => new ApproveProposalUseCase(access, null!, null!).HandleAsync(new ApproveProposalCommand(Opened, Checkout), Token),
        ["words of the pull request"] = access => new EditPullRequestDescriptionUseCase(access, null!).HandleAsync(new EditPullRequestDescriptionCommand(Opened, Checkout, "Stock", "Examples"), Token),
        ["pull request"] = access => new OpenPullRequestUseCase(access, null!, null!, null!, null!).HandleAsync(
            new OpenPullRequestCommand(Opened, Checkout, RepositoryBranch.Of(Forge.GitHub, "acme/checkout-api", "main"), Karim), Token),
    };

    private readonly InMemoryProposalRepository proposals = new();
    private readonly Unowned unowned = new() { Names = { new ApiName("api-stock") } };

    public static TheoryData<string> Refused => [.. Changes.Keys];

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Nobody_takes_it_further(string change)
    {
        var access = await OpenedAsync();

        var refused = await Assert.ThrowsAsync<ApiWithoutOwnerException>(() => Changes[change](access));

        Assert.Equal((new ApiName("api-stock"), OwnerKnowledge.Known), (refused.Api, refused.Knowledge));
    }

    [Fact]
    public async Task Its_team_still_refuses_it_and_accepts_it_once_the_API_has_an_owner_again()
    {
        var access = await OpenedAsync();
        var journal = new InMemoryDecisionJournal();

        await new RejectItemUseCase(access, proposals, journal, new FixedDecisionClock()).HandleAsync(new RejectItemCommand(Opened, Checkout, Example, Karim, new DecisionReason("plus de propriétaire")), Token);
        unowned.Names.Clear();
        await new AcceptItemUseCase(access, proposals, journal, new FixedDecisionClock()).HandleAsync(new AcceptItemCommand(Opened, Checkout, Example, Karim), Token);

        Assert.Equal(2, (await journal.DecisionsAsync(Checkout, Token)).Count);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<IProposalAccess> OpenedAsync()
    {
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new SubmitProposalCommand(Opened, Checkout, "api-stock", "1.4.0", Opened.Value,
            [new SubmittedFile("examples/api-stock-1.4.0.examples.yaml", "kind: APIExamples\n")], [new ReviewItemDraft(Example.Operation, Example.ItemName.Value, "nominal")]), Token);
        return new ProposalAccess(proposals, Contributor.OfTheTeam, unowned);
    }
}
