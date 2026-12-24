using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The part of an API its owner team leaves to the partners (FR-602, FR-607, FR-609), which decides what they read of its
/// breaking changes: a change of what is masked does not exist for them. The masks stand as they do on the contract in force.
/// When in doubt, nothing is shown.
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
    /// The changes of these a partner reads, in their order, each with what of its guide may leave the company: the guide is
    /// withheld in part or whole, never the change, and nothing says so.
    /// </summary>
    public IEnumerable<PartnerChange> Shown(IEnumerable<PublishedChange> published, InternalNames internals, ApiExamples delivered) =>
        published.Where(change => Shows(change.Change)).Select(change => new PartnerChange(
            change.Change, new PartnerGuide(change.PublishedOn(), new PartnerGuideText(ExplanationOf(change, internals), CodeOf(change, internals, delivered)))));

    /// <summary>Whether a partner reads this change: neither its operation nor its field is masked, and it names nothing that is.</summary>
    private bool Shows(NamedChange change)
    {
        var operation = change.Named();
        return !masks.Hide(operation) && !HidesPlaceOf(change) && !change.Texts().Any(MaskedNames.In(contract, masks).ButThoseLeftIn(Held(operation), masks).ToldBy);
    }

    /// <summary>
    /// Whether what changed is masked, or may be what was masked, in the place the new version gives it: the contract in
    /// force does not hold that place yet, so nothing says it is another field.
    /// </summary>
    private bool HidesPlaceOf(NamedChange change)
    {
        if (change.Spot() is not { } spot)
        {
            return false;
        }

        var about = masks.About(change.Named());
        return about.Cover(spot) || (about.MayHaveMovedTo(spot) && !Held(change.Named()).Any(operation => operation.HoldsField(spot)));
    }

    private string? ExplanationOf(PublishedChange change, InternalNames internals)
    {
        var text = change.Guide().Explanation.Text;
        return TextsOf(change).ToldBy(text) || internals.ToldBy(text) ? null : text;
    }

    /// <summary>
    /// The calls, unless they hold the values of a masked example or of the traffic, or name what is masked or internal. A
    /// field masked in the request is never named, even when a partner reads that name elsewhere: its value would follow it.
    /// </summary>
    private CallPair? CodeOf(PublishedChange change, InternalNames internals, ApiExamples delivered)
    {
        var operation = change.Change.Named();
        if (change.Guide().Calls is not { } calls || masks.Hide(operation, calls.Example.Name)
            || calls.Example.MayHoldTraffic(delivered.All.Where(example => example.Of(operation.Key))))
        {
            return null;
        }

        var told = TextsOf(change).AndOfRequests(Held(operation), masks);
        return calls.Code.Texts().Any(text => told.ToldBy(text) || internals.ToldBy(text)) ? null : calls.Code;
    }

    private MaskedNames TextsOf(PublishedChange change) =>
        MaskedNames.In(contract, masks).AndOfExamples(contract, masks).ButThoseLeftIn(Held(change.Change.Named()), masks);

    /// <summary>The operation of this change as the contract in force holds it; none when it holds none by that name.</summary>
    private IEnumerable<MaskableOperation> Held(NamedOperation operation) => contract.Where(held => held.Named.Key == operation.Key);
}
