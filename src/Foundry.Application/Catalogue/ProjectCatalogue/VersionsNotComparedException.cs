namespace Foundry.Application.Catalogue;

/// <summary>
/// A pass of the catalogue could not compare these proposed versions: the comparisons kept of them before stay, those of the others are
/// made and the catalogue is written.
/// </summary>
public sealed class VersionsNotComparedException(IEnumerable<VersionNotComparedException> reasons)
    : AggregateException("Some proposed versions could not be compared", reasons);
