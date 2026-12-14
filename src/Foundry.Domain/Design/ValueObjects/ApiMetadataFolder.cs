namespace Foundry.Domain.Design;

/// <summary>
/// What the folder of an API holds of its APIMetadata: the dispatchers its files already fix, and the names of its files,
/// so that the generation neither replaces a dispatcher nor rewrites a file it did not write (#626 AC-07).
/// </summary>
public sealed class ApiMetadataFolder(IReadOnlyList<FixedDispatcher> fixedDispatchers, IReadOnlyList<string> files)
{
    public IReadOnlyList<FixedDispatcher> FixedDispatchers() => fixedDispatchers;

    public bool Holds(string file) => files.Contains(file);
}
