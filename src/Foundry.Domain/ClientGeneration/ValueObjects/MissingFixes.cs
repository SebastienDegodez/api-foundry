namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Why a call has no fix although the guides of its changes are published (FR-505): for these calls, nothing where they are has
/// the name of the field to add, which the person can remedy; for the others, <paramref name="otherwise"/>.
/// </summary>
public sealed class MissingFixes(IEnumerable<EditedCall> withoutValue, MissingFix otherwise)
{
    private readonly HashSet<EditedCall> withoutValue = [.. withoutValue];

    internal MissingFix Of(TouchedCall call) => call.Changes.Any(change => withoutValue.Contains(new EditedCall(call.Line, change))) ? MissingFix.NoValueOfItsName : otherwise;
}
