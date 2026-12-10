using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Why an AI call was made, as the journal writes and reads it (E1.7, §11 Audit), and the store that keeps no AI output.
/// </summary>
public sealed class AiCallReasonTests
{
    [Fact]
    public void EachReasonIsReadBackFromTheTextTheJournalWrites()
    {
        Assert.Equal("unwritten-gaps", AiCallReason.UnwrittenGaps.Text());
        Assert.Equal("requested-regeneration", AiCallReason.RequestedRegeneration.Text());
        foreach (var reason in Enum.GetValues<AiCallReason>())
        {
            Assert.Equal(reason, AiCallReasonExtensions.WithText(reason.Text()));
        }
    }

    [Fact]
    public void ALineWithoutReasonOrWithAnotherOneIsACallAboutUnwrittenGaps()
    {
        Assert.Equal(AiCallReason.UnwrittenGaps, AiCallReasonExtensions.WithText(null));
        Assert.Equal(AiCallReason.UnwrittenGaps, AiCallReasonExtensions.WithText("later-reason"));
    }
}
