namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the application of Foundry lacks rights the mocks need on the sandbox repository, each named as the forge names it: <c>checks: read</c> (FR-604).</summary>
public sealed class SandboxRightMissingException(IReadOnlyList<string> missing) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SandboxRightMissing";

    public IReadOnlyList<string> Missing { get; } = missing;
}
