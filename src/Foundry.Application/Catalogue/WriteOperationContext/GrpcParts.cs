using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What an answer gives in full of a gRPC method: the messages and the enumerations by their name, each once whichever way it goes, and each example, none in the
/// place of one that is named alone.
/// </summary>
internal sealed record GrpcParts(IReadOnlyDictionary<string, OperationContextMarkdown> Types, IReadOnlyList<OperationContextMarkdown?> Exchanges)
{
    /// <summary>Everything named alone.</summary>
    internal static GrpcParts NoneOf(GrpcMethodViewModel page) =>
        new(new Dictionary<string, OperationContextMarkdown>(StringComparer.Ordinal), new OperationContextMarkdown?[ExamplesOf(page).Count]);

    /// <summary>
    /// What this room holds: the message sent and the one received, each shortened rather than named alone, the first leaving the other half of the room when it
    /// needs it, then the enumerations they name, then the other messages, the other enumerations and the examples, each whole or named alone.
    /// </summary>
    internal static GrpcParts Of(Func<Phrase, string> say, GrpcMethodViewModel page, AnswerRoom room)
    {
        var given = new Dictionary<string, OperationContextMarkdown>(StringComparer.Ordinal);
        if (page.Detail is { } detail)
        {
            var main = MainOf(detail);
            GiveMain(given, main, room);
            var named = main.SelectMany(message => message.Fields).Select(field => field.Type).ToHashSet(StringComparer.Ordinal);
            var enumerations = detail.Enumerations.ToLookup(enumeration => named.Contains(enumeration.Name));
            Give(given, enumerations[true].Select(enumeration => (enumeration.Name, room.Shortened(GrpcLines.Of(enumeration), room.Left / 2))));
            var others = detail.Sent.Messages.Concat(detail.Received.Messages).DistinctBy(message => message.Name).Where(message => !given.ContainsKey(message.Name));
            Give(given, others.ToList().Select(message => (message.Name, room.Whole(GrpcLines.Of(message)))));
            Give(given, enumerations[false].Select(enumeration => (enumeration.Name, room.Whole(GrpcLines.Of(enumeration)))));
        }

        return new(given, [.. ExamplesOf(page).Select(example => example.ReadableByAgents ? room.Whole(Exchange(say, example)) : null)]);
    }

    /// <summary>The message sent, then the one received unless it is the same.</summary>
    private static List<GrpcMessageViewModel> MainOf(GrpcMethodDetailViewModel detail) =>
        [.. detail.Sent.Messages.Take(1).Concat(detail.Received.Messages.Take(1)).DistinctBy(message => message.Name)];

    private static void GiveMain(Dictionary<string, OperationContextMarkdown> given, List<GrpcMessageViewModel> main, AnswerRoom room)
    {
        foreach (var (place, message) in main.Index())
        {
            var next = main.Skip(place + 1).Sum(other => room.LengthOf(GrpcLines.Of(other)));
            Give(given, [(message.Name, room.Shortened(GrpcLines.Of(message), next == 0 ? room.Left : Math.Max(room.Left / 2, room.Left - next)))]);
        }
    }

    private static void Give(Dictionary<string, OperationContextMarkdown> given, IEnumerable<(string Name, OperationContextMarkdown? Part)> parts)
    {
        foreach (var (name, part) in parts)
        {
            if (part is not null)
            {
                given[name] = part;
            }
        }
    }

    private static IReadOnlyList<GrpcExampleViewModel> ExamplesOf(GrpcMethodViewModel page) => page.Mock?.Examples ?? [];

    /// <summary>The message of an example, its response or its error, and its call as a command when the mock answers it with this example.</summary>
    private static OperationContextMarkdown Exchange(Func<Phrase, string> say, GrpcExampleViewModel example)
    {
        var context = AnswerParts.Part(say);
        AnswerParts.WriteText(context, say, "ui.grpc.examples.request", example.Request);
        if (example.Error is { } status)
        {
            WriteError(context, say, status, example.Response);
        }
        else
        {
            AnswerParts.WriteText(context, say, "ui.grpc.examples.response", example.Response);
        }

        AnswerParts.WriteText(context, say, "ui.grpc.examples.command", example.Command);
        return context;
    }

    private static void WriteError(OperationContextMarkdown context, Func<Phrase, string> say, string status, string text)
    {
        if (text.Length == 0)
        {
            context.Paragraph(say(Phrase.Label("ui.grpc.examples.error.none", status)));
            return;
        }

        context.Paragraph(say(Phrase.Label("ui.grpc.examples.error", status)));
        context.Contract([text]);
    }
}
