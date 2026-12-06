namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a promotion or a discard of a value the team space's memory does not propose (E4.2): unknown, below its
/// threshold, discarded or promoted already, out of bounds, or learned by another team space (§11 Isolation). Names the
/// field and the value as they were asked for; the entry point picks the message.
/// </summary>
public sealed class LearnedValueNotFoundException(string field, string value) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "LearnedValueNotFound";

    /// <summary>The field asked for.</summary>
    public string Field { get; } = field;

    /// <summary>The value asked for.</summary>
    public string Value { get; } = value;
}
