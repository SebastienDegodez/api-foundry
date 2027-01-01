namespace Foundry.Application.Catalogue;

/// <summary>An example of a mock by its name and its facts, and whether an agent may read its call and its response.</summary>
internal sealed record NamedExample(IReadOnlyList<Phrase> Facts, bool ReadableByAgents);

/// <summary>
/// The examples of the mock of a GraphQL operation or of a gRPC method in the Markdown an agent reads: each by its name and its facts, then its call and its
/// response, unless an agent may not read them or they no longer fit; how many no longer fit, and how many Foundry left out, is said after the last one.
/// </summary>
internal static class MockExamplesMarkdown
{
    /// <summary>The characters of the names and the facts a bounded answer gives.</summary>
    private const int MostOfNames = 6_000;

    /// <summary>How many of the first examples a bounded answer names.</summary>
    internal static int Fitting(Func<Phrase, string> say, IEnumerable<NamedExample> examples) =>
        AnswerParts.Fitting(examples.Select(example => NameOf(say, example).Length()), MostOfNames);

    /// <summary>These examples, each with its exchange, none when it is not given.</summary>
    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<NamedExample> examples, IReadOnlyList<OperationContextMarkdown?> exchanges, int leftOut)
    {
        var cut = 0;
        foreach (var (example, exchange) in examples.Zip(exchanges))
        {
            context.Add(NameOf(say, example));
            if (exchange is not null)
            {
                context.Add(exchange);
            }

            cut += example.ReadableByAgents && exchange is null ? 1 : 0;
        }

        if (cut > 0)
        {
            context.Paragraph(say(OperationContextWords.Cut("operation.context.example.cut", cut)));
        }

        if (EventMockWords.LeftOut("ui.channels.examples", leftOut) is { } uncounted)
        {
            context.Paragraph(say(uncounted));
        }
    }

    private static OperationContextMarkdown NameOf(Func<Phrase, string> say, NamedExample example)
    {
        var context = AnswerParts.Part(say);
        context.Contract(ChannelMarkdown.Lines(say, example.Facts));
        if (!example.ReadableByAgents)
        {
            context.Paragraph(say(Phrase.Label("operation.context.example.withheld")));
        }

        return context;
    }
}
