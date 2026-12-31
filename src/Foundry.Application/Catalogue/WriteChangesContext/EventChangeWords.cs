namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the changes of an Events API, chosen as the page chooses them (webui <c>shared/kernel/eventChanges.ts</c>): the
/// message, then what changes in it, « OrderCreated · champ amount retiré », « canal retiré »; and each place that was not compared,
/// with why, « orders/created (l'API envoie) · OrderCreated · contenu : écrit en Avro ».
/// </summary>
internal static class EventChangeWords
{
    private const string Header = "header";
    private static readonly string[] Markers = ["[oneOf]", "[anyOf]"];

    /// <summary>Whether this change is one of a channel or of its messages.</summary>
    public static bool IsOfAChannel(ApiChangeViewModel change) => change is { Kind: "channel" } or { Part: "sends" or "receives" };

    public static Phrase Change(ApiChangeViewModel change)
    {
        var key = $"ui.changes.event.{change.Kind}.{change.Sign}";
        IReadOnlyList<Phrase> parameters = [What(change.Location), change.Value, string.Concat(change.Location.Take(1))];
        var words = Phrase.LabelIfAny($"{key}.{change.Verdict}", parameters, Phrase.Label(key, [.. parameters]));
        return change.Location.Count > 1 ? Phrase.Joined(change.Location[0], Label("ui.operations.separator"), words) : words;
    }

    /// <summary>What the page of an Events API says beside its comparisons: what Foundry compares, and whom it knows to listen.</summary>
    public static Phrase Scope { get; } = Label("ui.changes.event.scope");

    /// <summary>« l'API envoie », « l'API reçoit ».</summary>
    public static Phrase Direction(ChannelSideViewModel channel) => Label("ui.changes.event.direction." + channel.Direction);

    /// <summary>The places that were not compared, then how many others are not named; nothing when everything was compared.</summary>
    public static IEnumerable<Phrase> NotCompared(UncomparedPlacesViewModel uncompared) =>
    [
        .. uncompared.Places.Select(NotCompared),
        .. uncompared.Others > 0 ? [ChangesContextWords.Counted("ui.changes.event.notCompared.others", uncompared.Others)] : (Phrase[])[],
    ];

    private static Phrase NotCompared(UncomparedPlaceOfChangesViewModel place)
    {
        IEnumerable<Phrase> channel = place.Channel is { } side ? [Label("ui.changes.event.side", side.Address, Direction(side))] : [];
        IEnumerable<Phrase> where = [.. channel, .. place.Location.Take(1).Select(Phrase.Text), .. place.Location.Count > 1 ? [What(place.Location)] : (Phrase[])[]];
        var why = Label($"ui.changes.event.notCompared.{place.Kind}{(place.Value.Length == 0 ? string.Empty : ".named")}", place.Value);
        return Label("ui.changes.event.notCompared.place", Phrase.Separated(Label("ui.operations.separator"), where), why);
    }

    /// <summary>« champ lines[].sku », « en-tête traceId », « contenu »: what of the message, by its location.</summary>
    private static Phrase What(IReadOnlyList<string> location)
    {
        var of = location.Skip(1).FirstOrDefault() == Header ? Header : "payload";
        var path = location.Skip(2).Where(segment => !Markers.Contains(segment)).Aggregate(string.Empty, Joined);
        return path.Length == 0 ? Label("ui.changes.event." + of) : Label($"ui.changes.event.{of}.field", path);
    }

    private static string Joined(string path, string segment) => path.Length == 0 || segment == "[]" ? path + segment : path + "." + segment;

    private static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label(key, parameters);
}
