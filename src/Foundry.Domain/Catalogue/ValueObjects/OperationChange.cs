namespace Foundry.Domain.Catalogue;

/// <summary>One change of an operation, with the judgement of <c>diff.classifier v1</c> (FR-301).</summary>
public sealed record OperationChange(ChangeSite Site, ChangeJudgement Judgement)
{
    /// <summary>The kinds of <c>diff.classifier v1</c> that hold a field.</summary>
    private static readonly string[] Holders = ["property", "parameter", "body", "response"];

    /// <summary>Whether it breaks a consumer.</summary>
    public bool IsBreaking() => Judgement.IsBreaking();

    /// <summary>What identifies it: where it sits, what changed and its sign.</summary>
    internal IEnumerable<string> Fingerprint() => [.. Site.Fingerprint(), .. Judgement.Fingerprint()];

    /// <summary>Whether this field is gone with what it removes: the field, one that holds it, the body or the response it was in.</summary>
    internal bool Removes(FieldSpot field) => Judgement.Sign.Text == "removed" && Holders.Contains(Site.Facet.Kind.Text) && Site.Place.Holds(field);

    /// <summary>Whether it removes its operation, or its side of a channel: <c>diff.classifier v1</c> writes it of kind <c>operation</c> or <c>channel</c>, <c>removed</c>.</summary>
    public bool RemovesItsOperation() => Site.Facet.Kind.Text is "operation" or "channel" && Judgement.Sign.Text == "removed";
}
