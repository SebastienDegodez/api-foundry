using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// A method of a gRPC service in the Markdown an agent reads, in the order of its page: what its contract says of it, its streams, the message sent and the one
/// received with those they lead to, the enumerations they name, the examples of its mock, then the call to copy. The whole stays within the length an agent
/// reads: around the frame (<see cref="GrpcFrame"/>), the message of the method each way is given without its descriptions, then without its last fields, rather
/// than not at all; the others are named alone when they no longer fit (<see cref="GrpcParts"/>). What Foundry could not read is said, and the examples stay beside it.
/// </summary>
internal static class GrpcMarkdown
{
    /// <summary>The characters kept for the words that change with what is written: how many are named alone, and those given elsewhere.</summary>
    private const int Margin = 1_500;

    /// <summary>The characters of the names of the enumerations given without their values: a method may name thousands.</summary>
    private const int MostOfNames = 2_000;

    /// <summary>Why no address of a mock is given: Microcks answers gRPC on a port of its own, which the page and the Markdown of each method give.</summary>
    internal static Phrase NoMock(bool grpc) => Phrase.Label(grpc ? "ui.grpc.mock.address" : "ui.operations.noMock");

    /// <summary>Where the mock answers; that nobody gave it otherwise, and how to run a command without it when the page gives one.</summary>
    internal static void WriteAddress(OperationContextMarkdown context, Func<Phrase, string> say, GrpcMethodViewModel page)
    {
        if (page.MockAddress is { } mock)
        {
            context.Paragraph(say(Phrase.Label(mock.Tls ? "ui.grpc.address.tls" : "ui.grpc.address.known")));
            context.Contract([mock.Address]);
            return;
        }

        context.Paragraph(say(Phrase.Label("ui.grpc.address.unknown")));
        if (page.Detail?.Call?.Command is not null || (page.Mock?.Examples ?? []).Any(example => example is { ReadableByAgents: true, Command: not null }))
        {
            context.Paragraph(say(Phrase.Label("ui.grpc.address.variable")));
        }
    }

    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, ApiOperationViewModel api, GrpcMethodViewModel page)
    {
        AnswerParts.WriteOperation(context, say, api, page.Method);
        var frame = GrpcFrame.Of(say, page.Detail, shared: false);
        if (Written(say, page, frame, GrpcParts.NoneOf(page)).Length() > AgentAnswerCap.Most / 2)
        {
            page = page with { Mock = GrpcFrame.Named(say, page.Mock) };
            frame = GrpcFrame.Of(say, page.Detail, shared: true);
        }

        var left = AgentAnswerCap.Most - Margin - context.Length() - Written(say, page, frame, GrpcParts.NoneOf(page)).Length();
        context.Add(Written(say, page, frame, GrpcParts.Of(say, page, new AnswerRoom(say, left))));
    }

    private static OperationContextMarkdown Written(Func<Phrase, string> say, GrpcMethodViewModel page, GrpcFrame? frame, GrpcParts parts)
    {
        var context = AnswerParts.Part(say);
        if (frame is not null)
        {
            context.Add(frame.Said);
            WriteMessages(context, say, page.Detail!, parts);
            WriteEnumerations(context, say, page.Detail!.Enumerations, parts);
        }
        else
        {
            context.Paragraph(say(GrpcMethodWords.Unread(page.Reading)));
        }

        if (page is not { Detail: null, Mock: null })
        {
            WriteExamples(context, say, page, parts);
        }

        if (frame is not null)
        {
            context.Heading(2, say(Phrase.Label("ui.grpc.call")));
            foreach (var note in GrpcMethodWords.Call(page.Detail!))
            {
                context.Paragraph(say(note));
            }

            context.Add(frame.Call);
        }

        return context;
    }

    /// <summary>The messages each way, one that goes both ways given with those sent, unless it is the one the method gives.</summary>
    private static void WriteMessages(OperationContextMarkdown context, Func<Phrase, string> say, GrpcMethodDetailViewModel detail, GrpcParts parts)
    {
        var received = detail.Received.Messages.Take(1).Select(message => message.Name).Except(detail.Sent.Messages.Take(1).Select(message => message.Name));
        var sent = detail.Sent.Messages.Select(message => message.Name).Except(received).ToHashSet(StringComparer.Ordinal);
        WriteFlow(context, say, "ui.grpc.sent", detail.Sent, parts, sent.Contains);
        WriteFlow(context, say, "ui.grpc.received", detail.Received, parts, name => !sent.Contains(name));
    }

    /// <summary>What goes one way: the messages given <paramref name="here"/>, the names of those given the other way, then of those not given.</summary>
    private static void WriteFlow(OperationContextMarkdown context, Func<Phrase, string> say, string title, GrpcFlowViewModel flow, GrpcParts parts, Func<string, bool> here)
    {
        context.Heading(2, say(Phrase.Label(flow.Streamed ? title + ".stream" : title)));
        if (flow.Kind != GrpcTypeKind.Message)
        {
            context.Contract([say(ChannelWords.LabelOf("ui.grpc.", flow.Kind, SetBackWords.OnOneLine(flow.Type)))]);
        }

        var given = flow.Messages.Select(message => message.Name).ToLookup(parts.Types.ContainsKey);
        foreach (var message in given[true].Where(here))
        {
            context.Add(parts.Types[message]);
        }

        WriteNames(context, say, [.. given[true].Where(name => !here(name)).Select(name => GrpcMethodWords.Elsewhere(AnswerParts.ShortName(name)))]);
        WriteNames(context, say, [.. given[false].Select(name => GrpcMethodWords.FieldsOf(AnswerParts.ShortName(name)))]);
        WriteCount(context, say, "grpc.context.messages.cut", given[false].Count());
        if (flow.LeftOut > 0)
        {
            context.Paragraph(say(Phrase.Label("ui.grpc.leftOut.messages", OperationContextWords.Count(flow.LeftOut))));
        }
    }

    /// <summary>The enumerations the messages name, those whose values are given, then the names of the first others.</summary>
    private static void WriteEnumerations(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<GrpcEnumerationViewModel> enumerations, GrpcParts parts)
    {
        if (enumerations.Count == 0)
        {
            return;
        }

        context.Heading(2, say(Phrase.Label("ui.grpc.enumerations")));
        var given = enumerations.Select(enumeration => enumeration.Name).ToLookup(parts.Types.ContainsKey);
        foreach (var enumeration in given[true])
        {
            context.Add(parts.Types[enumeration]);
        }

        var names = given[false].Select(name => GrpcMethodWords.ValuesOf(AnswerParts.ShortName(name))).ToList();
        WriteNames(context, say, [.. names.Take(AnswerParts.Fitting(names.Select(name => say(name).Length), MostOfNames))]);
        WriteCount(context, say, "grpc.context.values.cut", names.Count);
    }

    private static void WriteNames(OperationContextMarkdown context, Func<Phrase, string> say, IReadOnlyList<Phrase> names)
    {
        if (names.Count > 0)
        {
            context.Contract(ChannelMarkdown.Lines(say, names));
        }
    }

    private static void WriteCount(OperationContextMarkdown context, Func<Phrase, string> say, string key, int count)
    {
        if (count > 0)
        {
            context.Paragraph(say(OperationContextWords.Cut(key, count)));
        }
    }

    /// <summary>What the mock serves of the streams, how it chooses among its examples, then each of them.</summary>
    private static void WriteExamples(OperationContextMarkdown context, Func<Phrase, string> say, GrpcMethodViewModel page, GrpcParts parts)
    {
        context.Heading(2, say(Phrase.Label("ui.grpc.examples")));
        if (page.Detail is { } detail)
        {
            context.Paragraph(say(ChannelWords.LabelOf("ui.grpc.mock.", detail.Mock)));
        }

        var choice = say(GrpcMethodWords.Mock(page.Mock));
        if (page.Mock is { Compared.Count: > 0 })
        {
            context.Contract([choice]);
        }
        else
        {
            context.Paragraph(choice);
        }

        if (page.Mock is { } mock && GrpcMethodWords.CutsCompared(mock))
        {
            context.Paragraph(say(Phrase.Label("grpc.context.text.cut")));
        }

        MockExamplesMarkdown.Write(context, say, GrpcFrame.NamesOf(page.Mock), parts.Exchanges, page.Mock?.LeftOut ?? 0);
    }
}
