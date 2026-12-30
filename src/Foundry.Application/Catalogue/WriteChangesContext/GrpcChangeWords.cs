namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of the changes of a gRPC service, chosen as the page chooses them (webui <c>shared/kernel/grpcChanges.ts</c>): the field, the
/// value or the message, then what changes of it, « champ amount : le numéro change (2 → 5) »; then what the change does to the exchanges and
/// to the code of a client, two answers that differ.
/// </summary>
internal static class GrpcChangeWords
{
    /// <summary>What the page of a gRPC service says beside its comparisons: what Foundry compares, and whom it knows to call it.</summary>
    public static Phrase Scope { get; } = Label("scope");

    /// <summary>Whether this change is one of a gRPC service; a method removed or added is written as the operation of a REST API.</summary>
    public static bool IsOfAService(ApiChangeViewModel change) => change is { Kind: "obsolete" } or { Part: "sent" or "received" or "both" };

    /// <summary>
    /// The words of a change, by its side or its verdict when they have one for it (a field added that the client must send breaks it), else by
    /// what is changed: a field, a value or the whole of a type.
    /// </summary>
    public static Phrase Change(ApiChangeViewModel change)
    {
        var key = $"{change.Kind}.{change.Sign}";
        IReadOnlyList<Phrase> parameters = [string.Concat(change.Location.TakeLast(1)), change.Value];
        return Any($"{key}.{change.Part}", parameters, Any($"{key}.{change.Verdict}", parameters, Any($"{key}.{Subject(change)}", parameters, Label(key, [.. parameters]))));
    }

    /// <summary>« méthode », « message », « énumération ».</summary>
    public static Phrase Kind(SchemaElementViewModel element) => Label("kind." + element.Kind);

    /// <summary>« les échanges cassent · le code du client ne change pas ».</summary>
    public static Phrase Effects(ChangeEffectsViewModel effects) =>
        Phrase.Joined(Label("exchanges." + effects.Exchanges), Phrase.Label("ui.operations.separator"), Label("code." + effects.Code));

    /// <summary>« La v2 s'appelle acme.payments.v2.RefundService … »: the next version of a service is another one, which nobody calls without changing their code.</summary>
    public static Phrase ProposedApi(VersionComparisonViewModel comparison, string service) =>
        Label("proposedApi", ChangesContextWords.Version(comparison.ProposedVersion), MarkdownInline.Of(service));

    /// <summary>« La même pull request touche aussi acme.payments.v2.RefundService … »: another comparison that is not shown.</summary>
    public static Phrase LeftAside(string service) => Label("leftAside", MarkdownInline.Of(service));

    /// <summary>The value of an enumeration is under an equal sign, a field alone.</summary>
    private static string Subject(ApiChangeViewModel change) => change.Location.Count switch
    {
        0 => "type",
        1 => "field",
        _ => "value",
    };

    private static Phrase Any(string key, IReadOnlyList<Phrase> parameters, Phrase otherwise) => Phrase.LabelIfAny("ui.changes.grpc." + key, parameters, otherwise);

    private static Phrase Label(string key, params Phrase[] parameters) => Phrase.Label("ui.changes.grpc." + key, parameters);
}
