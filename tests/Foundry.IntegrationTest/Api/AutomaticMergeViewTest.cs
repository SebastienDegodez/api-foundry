using Foundry.Api.Proposals;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The automatic merge of a delivered proposal as the Review screen reads it (E1.16): a merge that stopped carries the
/// forge's words when they say something, none when they are blank. No route of the tests reaches a stopped merge: it needs
/// a forge that answers.
/// </summary>
public sealed class AutomaticMergeViewTest
{
    [Theory]
    [InlineData("the branch is protected", "the branch is protected")]
    [InlineData("  ", null)]
    [InlineData("", null)]
    public void A_stopped_merge_carries_the_words_of_the_forge_when_they_say_something(string words, string? detail)
    {
        var view = AutomaticMergeView.Of(new AutomaticMergeReviewViewModel(true, null, new MergeStatus(MergeState.Stopped, new MergeOutcome(MergeStopCause.CheckFailed, words))));

        Assert.Equal(("stopped", detail), (view.State, view.Detail));
    }
}
