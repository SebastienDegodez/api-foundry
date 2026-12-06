using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>What GitHub answered: its status and its JSON body (empty when none).</summary>
internal sealed record GitHubAnswer(int Status, JsonTree Body)
{
    public bool Succeeded() => Status is >= 200 and < 300;

    public bool Is(int expected) => Status == expected;
}
