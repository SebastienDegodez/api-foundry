using Foundry.Domain.SharedKernel;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>Which of the examples file and the AI examples file are written (E4.4).</summary>
public sealed class SeparatedExamplesTests
{
    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, true, false)]
    public void EachFileIsWrittenWhenItHoldsAnExampleAndTheExamplesFileAlsoWhenThereIsNoAiFile(
        bool plain, bool suggestedByAi, bool writesExamples, bool writesAi)
    {
        var separated = new SeparatedExamples(Examples(plain), Examples(suggestedByAi));

        Assert.Equal((writesExamples, writesAi), (separated.WritesExamplesFile(), separated.WritesAiFile()));
    }

    private static ExampleSet Examples(bool any) =>
        new(any ? [ExampleOf()] : []);

    private static Example ExampleOf() =>
        new(
            new ExampleKey(new OperationKey("GET /orders"), new ExampleName("read")),
            ExampleLabel.Of(Technique.Nominal),
            new ExampleExchange(
                new ExampleRequest(new ExampleParameters(new Dictionary<string, ExampleValue>()), null),
                new ExampleResponse("200", null)));
}
