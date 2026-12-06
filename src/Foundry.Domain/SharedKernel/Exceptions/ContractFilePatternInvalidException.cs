namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal of a pattern of contract files that is blank or not a glob (E5.6): names the text read; the entry point
/// picks the message.
/// </summary>
public sealed class ContractFilePatternInvalidException(string text) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractFilePatternInvalid";

    public string Text { get; } = text;
}
