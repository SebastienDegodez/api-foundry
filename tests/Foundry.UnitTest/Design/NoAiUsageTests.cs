using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The journal of an instance that enables no engine, such as the CLI (§11 Audit): a call is never refused, so a
/// generation is never kept from its values, and nothing is ever read back.
/// </summary>
public sealed class NoAiUsageTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task NeverRefusesACallAndHoldsNone()
    {
        var journal = new NoAiUsage();
        var read = new List<AiCallEntry>();

        Assert.True(await journal.RecordAsync(
            Payments,
            new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /pastry request.body.price (price)", new AiScore(1, 1)), TestContext.Current.CancellationToken));
        Assert.True(journal.Read(Payments, DateTimeOffset.MinValue, read.Add));
        Assert.Empty(read);
        Assert.Empty(journal.TeamSpaces());
    }

    [Fact]
    public async Task NeverRefusesACallAndHoldsNoneAsynchronously()
    {
        var journal = new NoAiUsage();
        var read = new List<AiCallEntry>();

        Assert.True(await journal.RecordAsync(
            Payments,
            new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /pastry request.body.price (price)", new AiScore(1, 1)),
            TestContext.Current.CancellationToken));
        Assert.True(await journal.ReadAsync(Payments, DateTimeOffset.MinValue, read.Add, TestContext.Current.CancellationToken));
        Assert.Empty(read);
        Assert.Empty(await journal.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheInstanceWithoutEngineAnswersNoQuestionAndKeepsNoOutput()
    {
        var question = new AiQuestion(new AiProvider("openai"), [new AskedField("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}")]);
        var api = ApiIdentity.Of("Pastry API", "1.0");
        var outputs = IAiOutputsGateway.None();

        Assert.Null(await new NoAiEngine().FillAsync(question, TestContext.Current.CancellationToken));
        await outputs.UpdateAsync(Payments, question.Provider, api, _ => throw new InvalidOperationException("nothing is kept"), TestContext.Current.CancellationToken);
        Assert.Empty((await outputs.WrittenAsync(Payments, question.Provider, api, TestContext.Current.CancellationToken)).Operations);
    }
}
