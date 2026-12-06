namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a confidence threshold that is not a decimal from 0 to 1 with at most two decimals (E4.3, E5.3): names the
/// text; the entry point picks the message.
/// </summary>
public sealed class ConfidenceThresholdInvalidException(string text) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ConfidenceThresholdInvalid";

    /// <summary>The threshold as it was written or typed.</summary>
    public string Text { get; } = text;
}
