using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// The GitHub App's installation on one repository: its identifier and the permissions the organisation granted it
/// (<c>contents: write</c>), read before any token is asked for.
/// </summary>
internal sealed record Installation(long Id, JsonTree Permissions)
{
    private const string Write = "write";

    /// <summary>The login the App writes under, as GitHub names it (<c>acme-foundry[bot]</c>).</summary>
    public string Login { get; init; } = string.Empty;

    /// <summary>The first of these permissions the installation may not write, named as GitHub names it (<c>contents:write</c>).</summary>
    public string? MissingWrite(IEnumerable<string> needed) =>
        needed.Where(permission => Permissions.Path(permission).AsText() != Write)
            .Select(permission => permission + ":" + Write)
            .FirstOrDefault();

    /// <summary>Every permission the installation may write, named as GitHub names it (<c>workflows</c>).</summary>
    public IEnumerable<string> Writes() =>
        Permissions.Properties().Where(permission => permission.Value.AsText(string.Empty) == Write).Select(permission => permission.Key);
}
