using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>What GitHub answered: its status and its JSON body (empty when none).</summary>
internal sealed record GitHubAnswer(int Status, JsonTree Body)
{
    /// <summary>Where GitHub says the repository is, once renamed; none in any other answer.</summary>
    public Uri? Location { get; init; }

    public bool Succeeded() => Status is >= 200 and < 300;

    public bool Is(int expected) => Status == expected;
}
