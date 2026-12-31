using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>The comparisons a pass keeps, and why some could not be made.</summary>
internal sealed record ComparedVersionsOfPass(VersionComparisons Comparisons, IReadOnlyList<VersionNotComparedException> Failures)
{
    /// <summary>Tells the failures together, once the catalogue is written.</summary>
    /// <exception cref="VersionsNotComparedException">One comparison at least could not be made.</exception>
    public void ThrowIfSomeFailed()
    {
        if (Failures.Count > 0)
        {
            throw new VersionsNotComparedException(Failures);
        }
    }
}
