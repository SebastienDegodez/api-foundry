namespace Foundry.Application.Catalogue;

/// <summary>
/// What is always written of a GraphQL operation around its types and its examples: what its schema says of it, its arguments, what it gives, the names of its
/// examples and its call. Whole up to half of what an agent reads; beyond, each keeps to its share and says what it left out.
/// </summary>
internal sealed record GraphQlFrame(OperationContextMarkdown Said, OperationContextMarkdown Sent, OperationContextMarkdown Received, OperationContextMarkdown Call)
{
    private const int Description = 2_000;
    private const int Reason = 1_000;
    private const int Arguments = 8_000;
    private const int Result = 4_000;
    private const int MostOfACall = 6_000;
    private const int Examples = 6_000;

    /// <summary>The frame of an operation, each part within its share when they are <paramref name="shared"/>; none when Foundry could not read it.</summary>
    internal static GraphQlFrame? Of(Func<Phrase, string> say, GraphQlRoom room, GraphQlOperationDetailViewModel? detail, bool shared) => detail is null ? null : new(
        WhatItIs(say, detail.Result, shared),
        detail.Arguments.Shown.Count == 0 ? NoArgument(say) : Fitted(room, GraphQlLines.Of(detail.Arguments), shared ? Arguments : int.MaxValue),
        Fitted(room, GraphQlLines.OfResult(detail.Result), shared ? Result : int.MaxValue),
        CallOf(say, detail.Call, shared ? MostOfACall : int.MaxValue));

    /// <summary>These lines within <paramref name="most"/> characters; when even the first does not fit, how many there are.</summary>
    private static OperationContextMarkdown Fitted(GraphQlRoom room, GraphQlLines lines, int most) => room.Shortened(lines, most) ?? room.Taken(lines.First(0));

    /// <summary>The examples a bounded answer names: the first ones, those beyond counted with those Foundry left out.</summary>
    internal static GraphQlMockViewModel? Named(Func<Phrase, string> say, GraphQlMockViewModel? mock)
    {
        var characters = 0;
        var named = (mock?.Examples ?? []).TakeWhile(example => (characters += NameOf(say, example).Length()) <= Examples).ToList();
        return mock is null ? null : mock with { Examples = named, LeftOut = mock.LeftOut + mock.Examples.Count - named.Count };
    }

    /// <summary>An example by its name and its facts, and that an agent may not read it when so.</summary>
    internal static OperationContextMarkdown NameOf(Func<Phrase, string> say, GraphQlExampleViewModel example)
    {
        var context = Part(say);
        context.Contract(ChannelMarkdown.Lines(say, GraphQlOperationWords.Example(example)));
        if (!example.ReadableByAgents)
        {
            context.Paragraph(say(Phrase.Label("operation.context.example.withheld")));
        }

        return context;
    }

    internal static OperationContextMarkdown Part(Func<Phrase, string> say) => new(say(Phrase.Label("operation.context.contract")));

    /// <summary>A text, announced by its title.</summary>
    internal static void WriteText(OperationContextMarkdown context, Func<Phrase, string> say, string title, string? text)
    {
        if (text is not null)
        {
            context.Paragraph(say(Phrase.Label(title)));
            context.Contract([text]);
        }
    }

    private static OperationContextMarkdown WhatItIs(Func<Phrase, string> say, GraphQlFieldViewModel result, bool shared)
    {
        var context = Part(say);
        if (result.Description is { } description)
        {
            context.Paragraph(say(Phrase.Label("operation.context.description")));
            WriteStart(context, say, description, shared ? Description : int.MaxValue);
        }

        if (result.Deprecation is { } reason)
        {
            context.Paragraph(say(GraphQlOperationWords.Abandoned));
            if (reason.Length > 0)
            {
                WriteStart(context, say, reason, shared ? Reason : int.MaxValue);
            }
            else
            {
                context.Paragraph(say(Phrase.Label("graphql.context.deprecation.unsaid")));
            }
        }

        return context;
    }

    private static void WriteStart(OperationContextMarkdown context, Func<Phrase, string> say, string text, int most)
    {
        context.Contract([GraphQlLines.StartOf(text, most)]);
        if (text.Length > most)
        {
            context.Paragraph(say(Phrase.Label("graphql.context.text.cut")));
        }
    }

    private static OperationContextMarkdown NoArgument(Func<Phrase, string> say)
    {
        var context = Part(say);
        context.Paragraph(say(Phrase.Label("ui.graphql.sent.none")));
        return context;
    }

    /// <summary>The query, its variables, then both as a command: each whole, down to the first that would pass <paramref name="most"/> characters.</summary>
    private static OperationContextMarkdown CallOf(Func<Phrase, string> say, GraphQlCallViewModel? call, int most)
    {
        var context = Part(say);
        (string Title, string? Text)[] texts = [("query", call?.Query), ("variables", call?.Variables), ("curl", call?.Curl)];
        var characters = 0;
        var fitting = texts.TakeWhile(one => (characters += one.Text?.Length ?? 0) <= most).ToList();
        foreach (var (title, text) in fitting)
        {
            WriteText(context, say, "ui.graphql.call." + title, text);
        }

        if (fitting.Count < texts.Length)
        {
            context.Paragraph(say(Phrase.Label("graphql.context.call.cut")));
        }

        return context;
    }
}
