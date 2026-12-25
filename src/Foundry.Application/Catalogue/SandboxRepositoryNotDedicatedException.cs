namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the repository holds something else than what a new one does and what Foundry writes: the sandbox repository is dedicated (FR-604).</summary>
public sealed class SandboxRepositoryNotDedicatedException(IReadOnlyList<string> extra) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SandboxRepositoryNotDedicated";

    public IReadOnlyList<string> Extra { get; } = extra;
}
