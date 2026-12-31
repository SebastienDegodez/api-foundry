using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A query or a mutation of a GraphQL API in the Markdown an agent reads, in the order of its page: what its schema says of it, its arguments, the
/// type it gives and its fields, the examples of its mock, then the call to copy. The whole stays within the length an agent reads: around the frame
/// (<see cref="GraphQlFrame"/>), the main type is given without its descriptions, then without its last fields, rather than not at all; from the first other
/// type or example that would make the answer too long, each is named alone. What Foundry could not read is said, and the examples stay beside it.
/// </summary>
internal static class GraphQlMarkdown
{
    /// <summary>The characters kept for the words that change with what is written: how many are named alone, and what stands above the call.</summary>
    private const int Margin = 500;

    /// <summary>The characters given of the name of a type named alone.</summary>
    private const int LongestName = 100;

    /// <summary>What is written in full, none in the place of what is named alone: each input type, each type to read, each example.</summary>
    private sealed record Parts(IReadOnlyList<OperationContextMarkdown?> Inputs, IReadOnlyList<OperationContextMarkdown?> Types, IReadOnlyList<OperationContextMarkdown?> Exchanges);

    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, ApiOperationViewModel api, GraphQlOperationViewModel page)
    {
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        context.Contract([page.Operation]);
        if (api.Downloadable)
        {
            context.Paragraph("[" + say(Phrase.Label("ui.api.contract.download")) + "](" + ContextAddress.OfContract(api.Api.Name) + ")");
        }

        var room = new GraphQlRoom(say, AgentAnswerCap.Most);
        var frame = GraphQlFrame.Of(say, room, page.Detail, shared: false);
        if (Written(say, page, frame, NoneOf(page)).Length() > AgentAnswerCap.Most / 2)
        {
            page = page with { Mock = GraphQlFrame.Named(say, page.Mock) };
            room = new GraphQlRoom(say, AgentAnswerCap.Most);
            frame = GraphQlFrame.Of(say, room, page.Detail, shared: true);
        }

        var left = AgentAnswerCap.Most - Margin - context.Length() - Written(say, page, frame, NoneOf(page)).Length();
        context.Add(Written(say, page, frame, PartsOf(say, page, room.After(left))));
    }

    private static Parts NoneOf(GraphQlOperationViewModel page) =>
        new(new OperationContextMarkdown?[TypesOf(page.Detail?.Inputs).Count], new OperationContextMarkdown?[TypesOf(page.Detail?.Types).Count], new OperationContextMarkdown?[ExamplesOf(page).Count]);

    /// <summary>The input types, which leave the main type half of the room when it needs it, then the main type, then the others and the examples.</summary>
    private static Parts PartsOf(Func<Phrase, string> say, GraphQlOperationViewModel page, GraphQlRoom room)
    {
        var types = TypesOf(page.Detail?.Types).Select(GraphQlLines.Of).ToList();
        var forInputs = room.After(Math.Max(room.Left / 2, room.Left - types.Take(1).Sum(room.LengthOf)));
        var inputs = TypesOf(page.Detail?.Inputs).Select(type => forInputs.Whole(GraphQlLines.Of(type))).ToList();
        var rest = forInputs.After(room.Left - inputs.Sum(input => input?.Length() ?? 0));
        var main = types.Take(1).Select(type => rest.Shortened(type, rest.Left)).ToList();
        if (inputs.Contains(null))
        {
            rest.Close();
        }

        return new(
            inputs,
            [.. main, .. types.Skip(1).Select(rest.Whole)],
            [.. ExamplesOf(page).Select(example => example.ReadableByAgents ? rest.Whole(Exchange(say, example)) : null)]);
    }

    private static IReadOnlyList<GraphQlTypeViewModel> TypesOf(GraphQlTypesViewModel? types) => types?.Choices ?? [];

    private static IReadOnlyList<GraphQlExampleViewModel> ExamplesOf(GraphQlOperationViewModel page) => page.Mock?.Examples ?? [];

    private static OperationContextMarkdown Written(Func<Phrase, string> say, GraphQlOperationViewModel page, GraphQlFrame? frame, Parts parts)
    {
        var context = GraphQlFrame.Part(say);
        if (frame is not null)
        {
            WriteDetail(context, say, page.Detail!, frame, parts);
        }
        else
        {
            context.Paragraph(say(GraphQlOperationWords.Unread(page.Reading)));
        }

        if (page is not { Detail: null, Mock: null })
        {
            WriteExamples(context, say, page.Mock, parts.Exchanges);
        }

        if (frame is not null)
        {
            WriteCall(context, say, page.Detail!.Call, frame, GraphQlOperationWords.CallNote(page.Mock, parts.Exchanges.Any(exchange => exchange is not null)));
        }

        return context;
    }

    private static void WriteDetail(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlOperationDetailViewModel detail, GraphQlFrame frame, Parts parts)
    {
        context.Add(frame.Said);
        context.Heading(2, say(Phrase.Label("ui.graphql.sent")));
        context.Add(frame.Sent);
        if (detail.Inputs.Choices.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.graphql.inputs")));
            WriteTypes(context, say, detail.Inputs, parts.Inputs);
        }

        context.Heading(2, say(Phrase.Label("ui.graphql.received")));
        context.Add(frame.Received);
        WriteTypes(context, say, detail.Types, parts.Types);
    }

    /// <summary>The types whose fields are given, then the names of the others, and how many Foundry left out.</summary>
    private static void WriteTypes(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlTypesViewModel types, IReadOnlyList<OperationContextMarkdown?> parts)
    {
        foreach (var fields in parts.OfType<OperationContextMarkdown>())
        {
            context.Add(fields);
        }

        var named = types.Choices.Zip(parts).Where(type => type.Second is null)
            .Select(type => say(GraphQlOperationWords.TypeName(type.First with { Name = GraphQlLines.StartOf(type.First.Name, LongestName) }))).ToList();
        if (named.Count > 0)
        {
            context.Contract(named);
            context.Paragraph(say(OperationContextWords.Cut("graphql.context.types.cut", named.Count)));
        }

        if (types.LeftOut > 0)
        {
            context.Paragraph(say(Phrase.Label("ui.graphql.leftOut", OperationContextWords.Count(types.LeftOut))));
        }
    }

    /// <summary>The examples as the page shows them, each with its call and its response when they are given.</summary>
    private static void WriteExamples(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlMockViewModel? mock, IReadOnlyList<OperationContextMarkdown?> exchanges)
    {
        context.Heading(2, say(Phrase.Label("ui.graphql.examples")));
        foreach (var note in GraphQlOperationWords.Mock(mock))
        {
            context.Paragraph(say(note));
        }

        var cut = 0;
        foreach (var (example, exchange) in (mock?.Examples ?? []).Zip(exchanges))
        {
            context.Add(GraphQlFrame.NameOf(say, example));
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

        if (EventMockWords.LeftOut("ui.channels.examples", mock?.LeftOut ?? 0) is { } leftOut)
        {
            context.Paragraph(say(leftOut));
        }
    }

    private static void WriteCall(OperationContextMarkdown context, Func<Phrase, string> say, GraphQlCallViewModel? call, GraphQlFrame frame, Phrase note)
    {
        context.Heading(2, say(Phrase.Label("ui.graphql.call")));
        context.Paragraph(say(call is null ? Phrase.Label("ui.graphql.call.none") : note));
        context.Add(frame.Call);
    }

    /// <summary>The call of an example, its response, and the same call as a command when the mock answers it with this example.</summary>
    private static OperationContextMarkdown Exchange(Func<Phrase, string> say, GraphQlExampleViewModel example)
    {
        var context = GraphQlFrame.Part(say);
        GraphQlFrame.WriteText(context, say, "ui.graphql.examples.query", example.Query);
        GraphQlFrame.WriteText(context, say, "ui.graphql.examples.variables", example.Variables);
        GraphQlFrame.WriteText(context, say, "ui.graphql.examples.response", example.Response);
        GraphQlFrame.WriteText(context, say, "ui.graphql.examples.curl", example.Curl);
        return context;
    }
}
