namespace Foundry.Application.Proposal;

/// <summary>
/// Whether a forge would merge a pull request now (E4.3): ready (open, mergeable, its required checks green), waiting
/// (checks running or required, a review required, the branch behind, a draft, an answer not given yet, a completion
/// under way), blocked (conflicts), closed without a merge, merged already, or retargeted: its base is no longer the
/// branch Foundry opened it on.
/// </summary>
public enum MergeReadiness
{
    Ready,
    Waiting,
    Blocked,
    Closed,
    Merged,
    Retargeted,
}
