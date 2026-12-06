namespace Foundry.Application.Proposal;

/// <summary>
/// What a forge did with a merge asked (E4.3): merged it, found its head moved from the commit Foundry pushed, refused
/// it, or took it to complete later.
/// </summary>
public enum ForgeMergeOutcome
{
    Merged,
    Moved,
    Refused,
    Pending,
}
