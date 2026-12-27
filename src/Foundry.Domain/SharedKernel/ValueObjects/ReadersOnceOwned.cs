namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Who outside the company an API is open to, by what was decided about it (A5.2, FR-601): the partner companies, and <paramref name="Everyone"/>
/// when it is public, a person not signed in included. They read nothing of it while it has no owner (A4.2), and read it again once it has one.
/// </summary>
public sealed record ReadersOnceOwned(IReadOnlyList<NamedPartner> Partners, bool Everyone)
{
    /// <summary>Whether somebody outside the company would read it.</summary>
    public bool Any() => Everyone || Partners.Count > 0;
}
