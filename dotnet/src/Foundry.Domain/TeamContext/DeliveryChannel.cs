namespace Foundry.Domain.TeamContext;

/// <summary>How a team space receives what Foundry generates: pull requests, or a ZIP archive (E1.1).</summary>
public sealed class DeliveryChannel
{
    private DeliveryChannel(string identifier, bool gitHubApp)
    {
        Identifier = identifier;
        RequiresGitHubApp = gitHubApp;
    }

    public static DeliveryChannel PullRequests { get; } = new("pull-requests", true);

    public static DeliveryChannel Zip { get; } = new("zip", false);

    public string Identifier { get; }

    /// <summary>Whether delivering through it needs the GitHub App installed on the repository.</summary>
    public bool RequiresGitHubApp { get; }

    /// <summary>The channel written as this text; refused when Foundry knows none so.</summary>
    public static DeliveryChannel Named(string text) =>
        new[] { PullRequests, Zip }.FirstOrDefault(channel => channel.Identifier == text)
            ?? throw new DeliveryChannelNotSupportedException(text);
}
