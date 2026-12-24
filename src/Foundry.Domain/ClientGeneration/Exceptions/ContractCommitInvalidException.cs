namespace Foundry.Domain.ClientGeneration;

/// <summary>Refusal: this text names no commit by its whole identifier (EP-007).</summary>
public sealed class ContractCommitInvalidException(string? text) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractCommitInvalid";

    public string Text { get; } = text ?? string.Empty;
}
