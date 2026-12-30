namespace Foundry.Application.Catalogue;

/// <summary>
/// The examples of a channel in the Markdown an agent reads, then where to listen to its mock. An example is named without its headers nor its
/// content when an agent may not read each of its values, and from the first one that would make the answer too long, as one of a REST API is.
/// </summary>
internal static class EventMockMarkdown
{
    /// <summary>The headers and the content of each example an agent may read, in the order of the page.</summary>
    internal static IReadOnlyList<OperationContextMarkdown> ReadableOf(Func<Phrase, string> say, EventChannelViewModel page) =>
        [.. (page.Mock?.Examples ?? []).Where(example => example.ReadableByAgents).Select(example => Content(say, example))];

    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, EventChannelViewModel page, ReadableExchanges exchanges)
    {
        if (page.Mock is { } mock)
        {
            WriteExamples(context, say, mock, page.Channel?.Messages ?? [], exchanges);
        }

        context.Heading(2, say(Phrase.Label("ui.channels.mock")));
        context.Paragraph(say(EventMockWords.Standing(page.Mock)));
        foreach (var target in page.Mock?.Targets ?? [])
        {
            context.Contract(ChannelMarkdown.Lines(say, EventMockWords.Listening(target, page.Mock!.EverySeconds)));
            WriteEach(context, say, EventMockWords.Untold(target, page.Mock.EverySeconds is not null));
        }

        WriteIfAny(context, say, EventMockWords.LeftOut("ui.channels.mock", page.Mock?.DestinationsLeftOut ?? 0));
    }

    private static void WriteExamples(
        OperationContextMarkdown context, Func<Phrase, string> say, EventMockViewModel mock, IReadOnlyList<CatalogueMessage> messages, ReadableExchanges exchanges)
    {
        context.Heading(2, say(Phrase.Label("ui.channels.examples")));
        if (mock is { Examples.Count: 0, LeftOut: 0 })
        {
            context.Paragraph(say(Phrase.Label("ui.channels.examples.none")));
        }

        var inFull = new Queue<OperationContextMarkdown>(exchanges.Readable.Take(exchanges.InFull));
        foreach (var example in mock.Examples)
        {
            context.Contract(ChannelMarkdown.Lines(say, EventMockWords.Example(example, messages)));
            if (example.Message is null && messages.Count > 1)
            {
                context.Paragraph(say(Phrase.Label("ui.channels.examples.unplaced")));
            }

            if (!example.ReadableByAgents)
            {
                context.Paragraph(say(Phrase.Label("channel.context.example.withheld")));
            }
            else if (inFull.TryDequeue(out var content))
            {
                context.Add(content);
            }
        }

        WriteIfAny(context, say, exchanges.Cut() is > 0 and var cut ? OperationContextWords.Cut("channel.context.example.cut", cut) : null);
        WriteIfAny(context, say, EventMockWords.LeftOut("ui.channels.examples", mock.LeftOut));
    }

    /// <summary>The headers of an example, when it has any, then its content as Microcks holds it.</summary>
    private static OperationContextMarkdown Content(Func<Phrase, string> say, EventExampleViewModel example)
    {
        var context = new OperationContextMarkdown(say(Phrase.Label("operation.context.contract")));
        if (example.Headers.Count > 0)
        {
            context.Paragraph(say(Phrase.Label("ui.channels.examples.headers")));
            context.Contract([.. example.Headers.Select(header => header.Name + ": " + header.Value)]);
        }

        context.Paragraph(say(Phrase.Label("ui.channels.examples.payload")));
        context.Contract([example.Content.Length > 0 ? example.Content : say(Phrase.Label("ui.channels.examples.empty"))]);
        return context;
    }

    private static void WriteEach(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<Phrase> notes)
    {
        foreach (var note in notes)
        {
            context.Paragraph(say(note));
        }
    }

    private static void WriteIfAny(OperationContextMarkdown context, Func<Phrase, string> say, Phrase? note) => WriteEach(context, say, note is null ? [] : [note]);
}
