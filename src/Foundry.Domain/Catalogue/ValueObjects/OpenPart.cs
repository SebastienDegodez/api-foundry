using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The part of an API its owner team leaves to the partners (FR-602, FR-607, FR-609), which decides what they read of its
/// breaking changes: a change of what is masked does not exist for them. The masks stand as they do on the contract in force.
/// A change is judged by the place of its field, a text by the names it writes; when in doubt, neither is shown.
/// </summary>
public sealed class OpenPart
{
    private readonly MaskableContract contract;
    private readonly PartnerMasks masks;

    private OpenPart(MaskableContract contract, PartnerMasks masks)
    {
        this.contract = contract;
        this.masks = masks;
    }

    public static OpenPart Of(MaskableContract contract, PartnerMasks put) => new(contract, contract.Followed(put));

    /// <summary>
    /// The changes of this version a partner reads, in their order, each with what of its guide this partner may read: the
    /// guide is withheld in part or whole, and nothing says so to the partner. The change is left out only when its own value, or an
    /// alternative on its way, names what this partner may not read.
    /// </summary>
    public IEnumerable<PartnerChange> Shown(PublishedVersion version, InternalNames internals) =>
        version.Changes.Where(change => Shows(version.Comparison, change.Change, internals))
            .Select(change => new PartnerChange(change.Change, new PartnerGuide(change.PublishedOn(), TextOf(change, internals))));

    /// <summary>The changes of this version this partner does not read, or whose guide they do not read whole: for the owner team alone.</summary>
    public IEnumerable<PublishedChange> Withheld(PublishedVersion version, InternalNames internals) =>
        version.Changes.Where(change => !Shows(version.Comparison, change.Change, internals) || TextOf(change, internals) != change.WholeText());

    /// <summary>Whether a partner reads this change: neither its operation nor its field is masked, and it names nothing that is, nor any of these names.</summary>
    private bool Shows(VersionComparison comparison, NamedChange change, InternalNames internals)
    {
        var operation = change.Named();
        return !masks.Hide(operation) && !HidesPlaceOf(comparison, change) && !change.Texts().Any(MaskedNames.InAChangeOf(operation, contract, masks).ToldBy)
            && !change.Texts().Where(text => text.Length > 0).Any(internals.ToldBy);
    }

    /// <summary>
    /// Whether what changed is masked, or may be what was masked in the place the new version gives it: a place the contract in
    /// force does not hold, of a masked field that no longer stands in its own.
    /// </summary>
    private bool HidesPlaceOf(VersionComparison comparison, NamedChange change)
    {
        var operation = change.Named();
        return change.Spot() is { } spot && masks.FieldsOf(operation).Any(masked =>
            masked.Holds(spot) || (masked.MayHaveMovedTo(spot) && !Holds(operation, spot) && !Keeps(comparison, operation, masked)));
    }

    /// <summary>Whether this field stands in the contract in force and stays there in the new version.</summary>
    private bool Keeps(VersionComparison comparison, NamedOperation operation, FieldSpot field) => Holds(operation, field) && !comparison.Removes(operation.Key, field);

    private PartnerGuideText TextOf(PublishedChange change, InternalNames internals) => new(ExplanationOf(change, internals), CodeOf(change, internals));

    private string? ExplanationOf(PublishedChange change, InternalNames internals)
    {
        var text = change.Guide().Explanation.Text;
        return NamesAbout(change.Change).ToldBy(text) || internals.ToldBy(text) ? null : text;
    }

    /// <summary>
    /// The calls, unless they hold the values of a masked example or of the traffic, or name what is masked or internal. A
    /// field masked in the request is never named, even when a partner reads that name elsewhere: its value would follow it.
    /// </summary>
    private CallPair? CodeOf(PublishedChange change, InternalNames internals)
    {
        var operation = change.Change.Named();
        if (change.Guide().Calls is not { } calls || masks.Hide(operation, calls.Example.Name) || calls.Example.MayHoldTraffic())
        {
            return null;
        }

        var told = NamesAbout(change.Change).AndOfRequests(Held(operation), masks);
        return calls.Code.Texts().Any(text => told.ToldBy(text) || internals.ToldBy(text)) ? null : calls.Code;
    }

    /// <summary>The names a text about this change may not write: what is masked, but the fields left in its operation and its own.</summary>
    private MaskedNames NamesAbout(NamedChange change) =>
        MaskedNames.In(contract, masks).AndOfExamples(contract, masks).ButThoseLeftIn(Held(change.Named()), masks).ButThoseOf(change);

    private bool Holds(NamedOperation operation, FieldSpot field) => Held(operation).Any(held => held.HoldsField(field));

    /// <summary>The operation of this change as the contract in force holds it; none when it holds none by that name.</summary>
    private IEnumerable<MaskableOperation> Held(NamedOperation operation) => contract.Where(held => held.Named.Key == operation.Key);
}
