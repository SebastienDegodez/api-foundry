namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the repository holds more than a README, a LICENSE and a <c>.gitignore</c>; each entry in excess at its root is
/// named (EP-007 Q1).
/// </summary>
public sealed class SdkRepositoryNotEmptyException(IReadOnlyList<string> extra) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryNotEmpty";

    /// <summary>The files and folders in excess, at the root of the repository.</summary>
    public IReadOnlyList<string> Extra { get; } = extra;
}
