using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The journal of an instance that enables no engine, such as the CLI (§11 Audit): a call is never refused, so a
/// generation is never kept from its values, and nothing is ever read back. Port of NoAiUsageTest.java.
/// </summary>
public sealed class NoAiUsageTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public void NeverRefusesACallAndHoldsNone()
    {
        var journal = new NoAiUsage();
        var read = new List<AiCallEntry>();

        Assert.True(journal.Record(
            Payments,
            new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /pastry request.body.price (price)", new AiScore(1, 1))));
        Assert.True(journal.Read(Payments, DateTimeOffset.MinValue, read.Add));
        Assert.Empty(read);
        Assert.Empty(journal.TeamSpaces());
    }
}
