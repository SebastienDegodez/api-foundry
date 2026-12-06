namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a pull request Foundry opened lives on its forge (E1.5, E4.3): its branches, the base it goes onto and the
/// head Foundry created, and its handle: its address, its number and the commit Foundry pushed.
/// </summary>
public sealed record PullRequestLocation(PullRequestBranches Branches, PullRequestHandle Handle)
{
    public PullRequestLocation(PullRequestBranches branches, Uri address, PullRequestPin pin)
        : this(branches, new PullRequestHandle(address, pin))
    {
    }

    public Uri Address()
    {
        return Handle.Address;
    }

    public PullRequestPin Pin()
    {
        return Handle.Pin;
    }
}
