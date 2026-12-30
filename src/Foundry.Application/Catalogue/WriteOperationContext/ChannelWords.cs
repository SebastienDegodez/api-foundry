namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the channel of an Events API, chosen as its page chooses them (webui <c>channels.ts</c>) and not yet said in a language: its
/// direction, its messages, what each carries, and the servers it is on.
/// </summary>
internal static class ChannelWords
{
    /// <summary>« Sens : L'API envoie les messages. Abonnez-vous au canal pour les recevoir. ».</summary>
    internal static Phrase Direction(CatalogueChannel channel) => Line("ui.channels.direction", Label("ui.channels.direction." + (channel.Direction ?? "unsaid")));

    /// <summary>Why Foundry shows nothing of the channel.</summary>
    internal static Phrase Unread(ChannelReading reading) => Label("ui.channels.reading." + CamelCase(reading.ToString()));

    /// <summary>Why no message is written; none when one is.</summary>
    internal static Phrase? NoMessage(CatalogueChannel channel) => channel switch
    {
        { Messages.Count: > 0 } => null,
        { Unresolved: true } => Label("ui.channels.message.unresolved"),
        _ => Label("ui.channels.message.none"),
    };

    /// <summary>What a message says of itself: its name, its title when it is another text, its type, then its description.</summary>
    internal static IReadOnlyList<Phrase> Message(CatalogueMessage message) =>
        [.. Named(message), .. Said(message.ContentType), .. Said(message.Description)];

    /// <summary>« Message : OrderCreated · Commande créée », or « Message : Message 2 » for one the contract does not name.</summary>
    internal static Phrase MessageLine(CatalogueMessage message, int place) =>
        Line("ui.channels.message", Phrase.Separated(Label("ui.operations.separator"), Named(message).DefaultIfEmpty(Numbered(place))));

    /// <summary>« Message 2 », by its place among those of the channel, from zero.</summary>
    internal static Phrase Numbered(int place) => Label("ui.channels.message.unnamed", OperationContextWords.Count(place + 1));

    /// <summary>What a message carries under its title (« Contenu », « En-têtes »): what it is, or why its fields are not written, then a line for each field.</summary>
    internal static IReadOnlyList<Phrase> Content(string title, CatalogueContent content) => [Label(title), Shape(content), .. content.Fields.SelectMany(OperationContextWords.ShortField)];

    /// <summary>A server Foundry could read: its name, its address and its protocol, what the contract says of it, set back as under a field, then how to open it.</summary>
    internal static IReadOnlyList<Phrase> Server(CatalogueServer server) =>
    [
        ServerName(server),
        Phrase.Separated(Label("ui.operations.separator"), [Or(OnOneLine(server.Address), "ui.channels.server.noAddress"), Or(OnOneLine(server.Protocol), "ui.channels.server.noProtocol")]),
        .. Said(server.Description is { } description ? OperationContextWords.Beneath(description) : null),
        Line("ui.operations.access", Access(server.Access)),
    ];

    /// <summary>The name of a server.</summary>
    internal static string ServerName(CatalogueServer server) => OnOneLine(server.Name)!;

    /// <summary>The servers the channel names and the contract does not declare; none when it declares them all, or when the channel is elsewhere.</summary>
    internal static Phrase? Undeclared(CatalogueChannel channel, IReadOnlyList<CatalogueServer> servers)
    {
        List<string> undeclared = channel.Unresolved ? [] : [.. (channel.Servers ?? []).Except(servers.Select(server => server.Name))];
        return undeclared.Count > 0 ? Label("ui.channels.servers.undeclared", OnOneLine(string.Join(", ", undeclared))!) : null;
    }

    /// <summary>Why no server is written: the channel is elsewhere, or the contract gives none; none when one is.</summary>
    internal static Phrase? NoServer(CatalogueChannel channel, IReadOnlyList<CatalogueServer> servers)
    {
        if (servers.Count > 0)
        {
            return null;
        }

        return Label(channel.Unresolved ? "ui.channels.servers.unresolved" : "ui.channels.servers.none");
    }

    private static Phrase Access(CatalogueAccess? access) => access switch
    {
        null => Label("ui.channels.access.unsaid"),
        { Security.Count: 0 } => Label("ui.operations.access.none"),
        _ => AccessWords.Choice(access.Security, access.SecurityOptional),
    };

    private static Phrase Shape(CatalogueContent content) => content switch
    {
        { Readable: false } => Label("ui.channels.content.unread"),
        { Format: { } format } => Label("ui.channels.content.format", format),
        { Type: { } type } => OperationContextWords.Shape(type),
        _ => Label("ui.channels.content.none"),
    };

    private static IEnumerable<Phrase> Named(CatalogueMessage message) => ((string?[])[message.Name, message.Title]).OfType<string>().Distinct().Select(Phrase.Text);

    private static IEnumerable<Phrase> Said(string? text) => text is null ? [] : [text];

    /// <summary>A text of the contract that holds in one line of Foundry: its line breaks made spaces, so that none starts a line of its own.</summary>
    private static string? OnOneLine(string? text) => text?.ReplaceLineEndings(" ");

    private static Phrase Or(string? text, string otherwise) => text is null ? Label(otherwise) : text;

    private static string CamelCase(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    internal static Phrase Line(string label, Phrase text) => Label("operation.context.line", Label(label), text);

    internal static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label(key, parameters);

    /// <summary>The label of a name of the domain, as the page writes its key (<c>noComponent</c>).</summary>
    internal static Phrase LabelOf<TName>(string prefix, TName name, params Phrase[] parameters)
        where TName : struct, Enum => Label(prefix + CamelCase(name.ToString()), parameters);
}
