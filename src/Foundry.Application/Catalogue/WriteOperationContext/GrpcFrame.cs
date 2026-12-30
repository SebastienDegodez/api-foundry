namespace Foundry.Application.Catalogue;

/// <summary>
/// What is always written of a gRPC method around its messages and its examples: what its contract says of it, its streams, the files Microcks misses, and its
/// call. Whole up to half of what an agent reads; beyond, each keeps to its share and says what it left out.
/// </summary>
internal sealed record GrpcFrame(OperationContextMarkdown Said, OperationContextMarkdown Call)
{
    private const int Description = 2_000;
    private const int MissingFiles = 2_000;
    private const int MostOfACall = 6_000;

    /// <summary>The frame of a method, each part within its share when they are <paramref name="shared"/>; none when Foundry could not read it.</summary>
    internal static GrpcFrame? Of(Func<Phrase, string> say, GrpcMethodDetailViewModel? detail, bool shared) => detail is null ? null : new(
        WhatItIs(say, detail, shared),
        AnswerParts.CallOf(say, [("ui.grpc.call.command", detail.Call?.Command), ("ui.grpc.call.message", detail.Call?.Message)], shared ? MostOfACall : int.MaxValue));

    /// <summary>The examples a bounded answer names: the first ones, those beyond counted with those Foundry left out.</summary>
    internal static GrpcMockViewModel? Named(Func<Phrase, string> say, GrpcMockViewModel? mock)
    {
        var named = MockExamplesMarkdown.Fitting(say, NamesOf(mock));
        return mock is null ? null : mock with { Examples = [.. mock.Examples.Take(named)], LeftOut = mock.LeftOut + mock.Examples.Count - named };
    }

    internal static IReadOnlyList<NamedExample> NamesOf(GrpcMockViewModel? mock) =>
        [.. (mock?.Examples ?? []).Select(example => new NamedExample(GrpcMethodWords.Example(example), example.ReadableByAgents))];

    private static OperationContextMarkdown WhatItIs(Func<Phrase, string> say, GrpcMethodDetailViewModel detail, bool shared)
    {
        var context = AnswerParts.Part(say);
        if (detail.Description is { } description)
        {
            context.Paragraph(say(Phrase.Label("operation.context.description")));
            AnswerParts.WriteStart(context, say, description, shared ? Description : int.MaxValue, "grpc.context.text.cut");
        }

        if (detail.Deprecated)
        {
            context.Paragraph(say(Phrase.Label("ui.grpc.method.deprecated")));
        }

        context.Paragraph(say(GrpcMethodWords.Streams(detail.Sent.Streamed, detail.Received.Streamed)));
        if (detail.MissingFiles.Count > 0)
        {
            context.Heading(3, say(Phrase.Label("ui.grpc.missing.title")));
            context.Paragraph(say(Phrase.Label("ui.grpc.missing.text")));
            AnswerParts.WriteStart(context, say, string.Join('\n', detail.MissingFiles), shared ? MissingFiles : int.MaxValue, "grpc.context.text.cut");
        }

        return context;
    }
}
