namespace Foundry.Domain.Design;

/// <summary>
/// What the folder of an API holds of its APIMetadata: the dispatchers its files already fix, so that the generation never
/// replaces one (#626 AC-07).
/// </summary>
public sealed class ApiMetadataFolder(IReadOnlyList<FixedDispatcher> fixedDispatchers)
{
    public IReadOnlyList<FixedDispatcher> FixedDispatchers() => fixedDispatchers;
}
