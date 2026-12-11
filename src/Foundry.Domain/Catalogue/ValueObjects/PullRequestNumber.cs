namespace Foundry.Domain.Catalogue;

/// <summary>The number of a pull request on its repository (FR-301).</summary>
public sealed record PullRequestNumber(int Value)
{
    /// <summary>Its order against another number of the same repository: the smaller first.</summary>
    internal int CompareWith(PullRequestNumber other) => Value.CompareTo(other.Value);
}
