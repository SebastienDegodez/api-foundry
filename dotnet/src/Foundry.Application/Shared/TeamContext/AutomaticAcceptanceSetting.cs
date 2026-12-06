namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Published record: the confidence threshold of a team space and whether it allows automatic acceptance above it (E4.3,
/// E1.13), only by the line <c>autoAccept: true</c> of its <c>config.yaml</c>: an absent key, any other value and a file
/// that cannot be read allow nothing (deny by default); and whether it also allows automatic merge, only by
/// <c>autoMerge: true</c> while automatic acceptance is allowed (E4.3). Evolution rule: additions only.
/// </summary>
public sealed record AutomaticAcceptanceSetting(ConfidenceThresholdSetting Threshold, bool Allowed, bool MergeAllowed)
{
    /// <summary>A setting that allows no automatic merge.</summary>
    public AutomaticAcceptanceSetting(ConfidenceThresholdSetting threshold, bool allowed)
        : this(threshold, allowed, false)
    {
    }
}
