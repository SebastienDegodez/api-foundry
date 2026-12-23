namespace Foundry.Domain.ClientGeneration;

/// <summary>What the portal says of a comparison: the version compared is only proposed, or merged; or its changes could not be classified.</summary>
public enum ComparisonStanding
{
    Proposed,
    Merged,
    Unclassified,
}
