namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repository a regeneration writes in (EP-007): the folder of its main branch, <paramref name="Repository"/>, and
/// <paramref name="Proposed"/>, a folder that holds the project, the changelog and the manifest of the pull request still open, at
/// their paths, read as data; none without one.
/// </summary>
internal sealed record SdkWorkingCopy(string Repository, string? Proposed = null);
