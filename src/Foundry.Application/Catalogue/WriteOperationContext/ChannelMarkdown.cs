namespace Foundry.Application.Catalogue;

/// <summary>
/// The channel of an operation of an Events API in the Markdown an agent reads, in the order of its page: what it announces, whether the API
/// sends or receives, the parameters of its address, each message with its content and its headers, the examples, where to listen to the mock,
/// then the servers. What Foundry could not read is said, and the examples and the mock stay beside it.
/// </summary>
internal static class ChannelMarkdown
{
    internal static void Write(OperationContextMarkdown context, Func<Phrase, string> say, EventChannelViewModel page, ReadableExchanges exchanges)
    {
        context.Heading(2, say(Phrase.Label("operation.context.operation")));
        context.Contract([page.Operation, .. AddressUnsaidBy(page)]);
        if (page.Channel is { } channel)
        {
            WriteWhatItAnnounces(context, say, channel);
            WriteMessages(context, say, channel);
        }
        else
        {
            context.Paragraph(say(ChannelWords.Unread(page.Reading)));
        }

        EventMockMarkdown.Write(context, say, page, exchanges);
        if (page.Channel is not null)
        {
            WriteServers(context, say, page.Channel, page.Servers);
        }
    }

    /// <summary>The address, when the name of the operation does not hold it already (<c>SEND sendCreated</c>).</summary>
    private static IEnumerable<string> AddressUnsaidBy(EventChannelViewModel page) =>
        page.Channel?.Address is { } address && !page.Operation.EndsWith(" " + address, StringComparison.Ordinal) ? [address] : [];

    private static void WriteWhatItAnnounces(OperationContextMarkdown context, Func<Phrase, string> say, CatalogueChannel channel)
    {
        WriteText(context, say, "operation.context.description", channel.Description);
        context.Paragraph(say(ChannelWords.Direction(channel)));
        WriteText(context, say, "ui.channels.purpose", channel.Purpose);
        if (channel.Access is { } access)
        {
            AccessesMarkdown.Write(context, say, access.Security, access.SecurityOptional);
        }

        if (channel.Parameters.Count > 0)
        {
            context.Heading(2, say(Phrase.Label("ui.channels.parameters")));
            context.Contracts([.. channel.Parameters.Select(field => Lines(say, OperationContextWords.Field(field, null)))], string.Empty);
        }
    }

    /// <summary>Each message, numbered when there are several: a name of the contract makes no heading.</summary>
    private static void WriteMessages(OperationContextMarkdown context, Func<Phrase, string> say, CatalogueChannel channel)
    {
        var several = channel.Messages.Count > 1;
        context.Heading(2, say(Phrase.Label(several ? "ui.channels.messages" : "ui.channels.message")));
        if (ChannelWords.NoMessage(channel) is { } none)
        {
            context.Paragraph(say(none));
        }

        foreach (var (place, message) in channel.Messages.Index())
        {
            if (several)
            {
                context.Heading(3, say(ChannelWords.Numbered(place)));
            }

            WriteMessage(context, say, message);
        }
    }

    private static void WriteMessage(OperationContextMarkdown context, Func<Phrase, string> say, CatalogueMessage message)
    {
        if (ChannelWords.Message(message) is { Count: > 0 } said)
        {
            context.Contract(Lines(say, said));
        }

        context.Contract(Lines(say, ChannelWords.Content("ui.channels.content", message.Payload)));
        if (message.Headers is { } headers)
        {
            context.Contract(Lines(say, ChannelWords.Content("ui.channels.headers", headers)));
        }
    }

    private static void WriteServers(OperationContextMarkdown context, Func<Phrase, string> say, CatalogueChannel channel, IReadOnlyList<CatalogueServer> servers)
    {
        context.Heading(2, say(Phrase.Label("ui.channels.servers")));
        foreach (var server in servers)
        {
            context.Contract(server.Unresolved ? [ChannelWords.ServerName(server)] : Lines(say, ChannelWords.Server(server)));
            if (server.Unresolved)
            {
                context.Paragraph(say(Phrase.Label("ui.channels.server.unresolved")));
            }
        }

        if (ChannelWords.Undeclared(channel, servers) is { } undeclared)
        {
            context.Contract([say(undeclared)]);
        }
        else if (ChannelWords.NoServer(channel, servers) is { } none)
        {
            context.Paragraph(say(none));
        }
    }

    private static void WriteText(OperationContextMarkdown context, Func<Phrase, string> say, string title, string? text)
    {
        if (text is not null)
        {
            context.Paragraph(say(Phrase.Label(title)));
            context.Contract([text]);
        }
    }

    internal static IReadOnlyList<string> Lines(Func<Phrase, string> say, IReadOnlyList<Phrase> lines) => [.. lines.Select(say)];
}
