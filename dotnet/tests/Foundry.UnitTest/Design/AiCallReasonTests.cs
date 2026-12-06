using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Why an AI call was made, as the journal writes and reads it (E1.7, §11 Audit), and the store that keeps no AI output.
/// Port of AiCallReasonTest.java.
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

    [Fact]
    public void TheStoreThatKeepsNothingAlwaysAnswersNoOutput()
    {
        var none = IAiOutputsGateway.None();
        var claims = new TeamSpaceId("claims-team");
        var copilot = new AiProvider("copilot-cli");
        var api = ApiIdentity.Of("Claims API", "0.9");

        none.Update(claims, copilot, api, _ => throw new InvalidOperationException("nothing is kept, nothing is changed"));

        Assert.Empty(none.Written(claims, copilot, api).Operations);
    }
}
