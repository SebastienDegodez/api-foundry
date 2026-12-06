namespace Foundry.Infrastructure.GitHub;

/// <summary>An installation token of the GitHub App, limited to one repository and to the permissions one exchange needs. Never shown.</summary>
internal sealed class InstallationToken(string value)
{
    public string Value { get; } = value;

    /// <summary>Never the token.</summary>
    public override string ToString() => "InstallationToken[****]";
}
