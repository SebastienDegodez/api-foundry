namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: Foundry's application lacks, on the repository, a right in writing the initialisation of an SDK will need; each
/// one missing is named, <c>workflows: write</c> for instance (EP-007 AC-02).
/// </summary>
public sealed class SdkRepositoryRightMissingException(IReadOnlyList<string> missing) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryRightMissing";

    /// <summary>Each right missing, as the forge names it, in writing: <c>workflows: write</c>.</summary>
    public IReadOnlyList<string> Missing { get; } = missing;
}
