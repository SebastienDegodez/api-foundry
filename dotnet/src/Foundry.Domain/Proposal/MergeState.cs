namespace Foundry.Domain.Proposal;

/// <summary>
/// Where an automatic merge stands (E4.3): awaiting the forge, merging (the rule asked the forge to merge, the forge
/// has not confirmed it yet), merged, or stopped for good.
/// </summary>
public enum MergeState
{
    Awaiting,
    Merging,
    Merged,
    Stopped,
}
