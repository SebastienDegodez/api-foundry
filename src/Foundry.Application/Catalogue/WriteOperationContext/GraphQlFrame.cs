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
    private const string TextCut = "graphql.context.text.cut";

    /// <summary>The frame of an operation, each part within its share when they are <paramref name="shared"/>; none when Foundry could not read it.</summary>
    internal static GraphQlFrame? Of(Func<Phrase, string> say, AnswerRoom room, GraphQlOperationDetailViewModel? detail, bool shared) => detail is null ? null : new(
        WhatItIs(say, detail.Result, shared),
        detail.Arguments.Shown.Count == 0 ? NoArgument(say) : Fitted(room, GraphQlLines.Of(detail.Arguments), shared ? Arguments : int.MaxValue),
        Fitted(room, GraphQlLines.OfResult(detail.Result), shared ? Result : int.MaxValue),
        AnswerParts.CallOf(
            say,
            [("ui.graphql.call.query", detail.Call?.Query), ("ui.graphql.call.variables", detail.Call?.Variables), ("ui.graphql.call.curl", detail.Call?.Curl)],
            shared ? MostOfACall : int.MaxValue));

    /// <summary>These lines within <paramref name="most"/> characters; when even the first does not fit, how many there are.</summary>
    private static OperationContextMarkdown Fitted(AnswerRoom room, GraphQlLines lines, int most) => room.Shortened(lines, most) ?? room.Taken(lines.First(0));

    /// <summary>The examples a bounded answer names: the first ones, those beyond counted with those Foundry left out.</summary>
    internal static GraphQlMockViewModel? Named(Func<Phrase, string> say, GraphQlMockViewModel? mock)
    {
        var named = MockExamplesMarkdown.Fitting(say, NamesOf(mock));
        return mock is null ? null : mock with { Examples = [.. mock.Examples.Take(named)], LeftOut = mock.LeftOut + mock.Examples.Count - named };
    }

    internal static IReadOnlyList<NamedExample> NamesOf(GraphQlMockViewModel? mock) =>
        [.. (mock?.Examples ?? []).Select(example => new NamedExample(GraphQlOperationWords.Example(example), example.ReadableByAgents))];

    private static OperationContextMarkdown WhatItIs(Func<Phrase, string> say, GraphQlFieldViewModel result, bool shared)
    {
        var context = AnswerParts.Part(say);
        if (result.Description is { } description)
        {
            context.Paragraph(say(Phrase.Label("operation.context.description")));
            AnswerParts.WriteStart(context, say, description, shared ? Description : int.MaxValue, TextCut);
        }

        if (result.Deprecation is { } reason)
        {
            context.Paragraph(say(SetBackWords.Abandoned));
            if (reason.Length > 0)
            {
                AnswerParts.WriteStart(context, say, reason, shared ? Reason : int.MaxValue, TextCut);
            }
            else
            {
                context.Paragraph(say(Phrase.Label("graphql.context.deprecation.unsaid")));
            }
        }

        return context;
    }

    private static OperationContextMarkdown NoArgument(Func<Phrase, string> say)
    {
        var context = AnswerParts.Part(say);
        context.Paragraph(say(Phrase.Label("ui.graphql.sent.none")));
        return context;
    }
}
