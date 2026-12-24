namespace Foundry.Domain.ClientGeneration;

/// <summary>A path of the repository, from its root, with forward slashes: <c>src/Generated/HostileApi</c>.</summary>
public sealed record RepositoryPath
{
    public RepositoryPath(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }

    public string Value { get; }

    /// <summary>Whether this path is inside that folder: <c>src/Generated/HostileApiV2</c> is not in <c>src/Generated/HostileApi</c>.</summary>
    public bool IsIn(RepositoryPath folder, StringComparison paths = StringComparison.Ordinal)
    {
        ArgumentNullException.ThrowIfNull(folder);
        return Value.StartsWith(folder.Value + "/", paths);
    }
}
