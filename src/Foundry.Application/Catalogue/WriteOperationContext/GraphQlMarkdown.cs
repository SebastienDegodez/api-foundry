namespace Foundry.Application.Catalogue;

/// <summary>
/// A query or a mutation of a GraphQL API in the Markdown an agent reads, in the order of its page: what its schema says of it, its arguments, the
/// type it gives and its fields, the examples of its mock, then the call to copy. The fields of each type to read, then the call and the
/// response of each example an agent may read, are its parts (<see cref="PartsOf"/>): from the first one that would make the answer too long, each is
/// named alone. What Foundry could not read is said, and the examples stay beside it.
/// </summary>
internal static class GraphQlMarkdown
{
    /// <summary>What an answer too long leaves out, in the order of the page: the fields of the types, those to send first, then the examples an agent may read.</summary>
    internal static IReadOnlyList<OperationContextMarkdown> PartsOf(Func<Phrase, string> say, GraphQlOperationViewModel page) =>
    [
        .. (page.Detail?.Inputs.Choices ?? []).Concat(page.Detail?.Types.Choices ?? []).Select(type => Fields(say, type)),
        .. (page.Mock?.Examples ?? []).Where(example => example.ReadableByAgents).Select(example => Exchange(say, example)),
    ];

    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, ApiOperationViewModel api, GraphQlOperationViewModel page, ReadableExchanges parts)
    {
        var inFull = new Queue<OperationContextMarkdown>(parts.Readable.Take(parts.InFull));
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        context.Contract([page.Operation]);
        if (api.Downloadable)
        {
            context.Paragraph("[" + say(Phrase.Label("ui.api.contract.download")) + "](" + ContextAddress.OfContract(api.Api.Name) + ")");
        }

        if (page.Detail is { } detail)
        {
            WriteWhatItIs(context, say, detail.Result);
            WriteSent(context, say, detail, inFull);
            WriteReceived(context, say, detail, inFull);
        }
        else
        {
            context.Paragraph(say(GraphQlOperationWords.Unread(page.Reading)));
        }

        var written = page is { Detail: null, Mock: null } ? 0 : WriteExamples(context, say, page.Mock, inFull);
        if (page.Detail is { Call: var call })
        {
            WriteCall(context, say, call, GraphQlOperationWords.CallNote(page.Mock, written > 0));
        }
    }

    private static void WriteWhatItIs(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlFieldViewModel result)
    {
        if (result.Description is { } description)
        {
            context.Paragraph(say(Phrase.Label("operation.context.description")));
            context.Contract([description]);
        }

        if (result.Deprecation is { } reason)
        {
            context.Paragraph(say(GraphQlOperationWords.Abandoned));
            context.Contracts(reason.Length > 0 ? [[reason]] : [], say(Phrase.Label("graphql.context.deprecation.unsaid")));
        }
    }

    private static void WriteSent(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlOperationDetailViewModel detail, Queue<OperationContextMarkdown> inFull)
    {
        context.Heading(2, say(Phrase.Label("ui.graphql.sent")));
        IReadOnlyList<string> arguments = ChannelMarkdown.Lines(say, [.. detail.Arguments.Shown.SelectMany(GraphQlOperationWords.Field)]);
        context.Contracts(arguments.Count > 0 ? [arguments] : [], say(Phrase.Label("ui.graphql.sent.none")));
        WriteLeftOut(context, say, detail.Arguments.LeftOut);
        if (detail.Inputs.Choices.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.graphql.inputs")));
            WriteTypes(context, say, detail.Inputs, inFull);
        }
    }

    private static void WriteReceived(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlOperationDetailViewModel detail, Queue<OperationContextMarkdown> inFull)
    {
        context.Heading(2, say(Phrase.Label("ui.graphql.received")));
        context.Contract(ChannelMarkdown.Lines(say, GraphQlOperationWords.Result(detail.Result)));
        WriteTypes(context, say, detail.Types, inFull);
    }

    /// <summary>The types whose fields are given in full, then the names of the others, and how many Foundry left out.</summary>
    private static void WriteTypes(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlTypesViewModel types, Queue<OperationContextMarkdown> inFull)
    {
        List<string> named = [];
        foreach (var type in types.Choices)
        {
            if (inFull.TryDequeue(out var fields))
            {
                context.Add(fields);
            }
            else
            {
                named.Add(say(GraphQlOperationWords.TypeName(type)));
            }
        }

        if (named.Count > 0)
        {
            context.Contract(named);
            context.Paragraph(say(OperationContextWords.Cut("graphql.context.types.cut", named.Count)));
        }

        WriteLeftOut(context, say, types.LeftOut);
    }

    /// <summary>The examples as the page shows them; answers how many are written with their call and their response.</summary>
    private static int WriteExamples(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlMockViewModel? mock, Queue<OperationContextMarkdown> inFull)
    {
        context.Heading(2, say(Phrase.Label("ui.graphql.examples")));
        foreach (var note in GraphQlOperationWords.Mock(mock))
        {
            context.Paragraph(say(note));
        }

        var (written, cut) = (0, 0);
        foreach (var example in mock?.Examples ?? [])
        {
            context.Contract(ChannelMarkdown.Lines(say, GraphQlOperationWords.Example(example)));
            if (!example.ReadableByAgents)
            {
                context.Paragraph(say(Phrase.Label("operation.context.example.withheld")));
            }
            else if (inFull.TryDequeue(out var exchange))
            {
                context.Add(exchange);
                written++;
            }
            else
            {
                cut++;
            }
        }

        if (cut > 0)
        {
            context.Paragraph(say(OperationContextWords.Cut("operation.context.example.cut", cut)));
        }

        if (EventMockWords.LeftOut("ui.channels.examples", mock?.LeftOut ?? 0) is { } leftOut)
        {
            context.Paragraph(say(leftOut));
        }

        return written;
    }

    private static void WriteCall(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlCallViewModel? call, Phrase note)
    {
        context.Heading(2, say(Phrase.Label("ui.graphql.call")));
        if (call is null)
        {
            context.Paragraph(say(Phrase.Label("ui.graphql.call.none")));
            return;
        }

        context.Paragraph(say(note));
        WriteText(context, say, "ui.graphql.call.query", call.Query);
        WriteText(context, say, "ui.graphql.call.variables", call.Variables);
        WriteText(context, say, "ui.graphql.call.curl", call.Curl);
    }

    private static OperationContextMarkdown Fields(Func<Phrase, string> say, GraphQlTypeViewModel type)
    {
        var context = new OperationContextMarkdown(say(Phrase.Label("operation.context.contract")));
        context.Contract(ChannelMarkdown.Lines(say, GraphQlOperationWords.Type(type)));
        WriteLeftOut(context, say, type.Fields.LeftOut);
        return context;
    }

    /// <summary>The call of an example, its response, and the same call as a command when the mock answers it with this example.</summary>
    private static OperationContextMarkdown Exchange(Func<Phrase, string> say, GraphQlExampleViewModel example)
    {
        var context = new OperationContextMarkdown(say(Phrase.Label("operation.context.contract")));
        WriteText(context, say, "ui.graphql.examples.query", example.Query);
        WriteText(context, say, "ui.graphql.examples.variables", example.Variables);
        WriteText(context, say, "ui.graphql.examples.response", example.Response);
        WriteText(context, say, "ui.graphql.examples.curl", example.Curl);
        return context;
    }

    private static void WriteText(OperationContextMarkdown context, Func<Phrase, string> say, string title, string? text)
    {
        if (text is not null)
        {
            context.Paragraph(say(Phrase.Label(title)));
            context.Contract([text]);
        }
    }

    private static void WriteLeftOut(OperationContextMarkdown context, Func<Phrase, string> say, int count)
    {
        if (count > 0)
        {
            context.Paragraph(say(Phrase.Label("ui.graphql.leftOut", OperationContextWords.Count(count))));
        }
    }
}
