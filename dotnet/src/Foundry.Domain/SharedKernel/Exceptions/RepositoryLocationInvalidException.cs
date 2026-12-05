namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal: a text that names no repository, branch or file path git and the forge accept (E1.1, E1.5). Carries the
/// text refused.
/// </summary>
public sealed class RepositoryLocationInvalidException(string text) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryLocationInvalid";

    public string Text { get; } = text;
}
