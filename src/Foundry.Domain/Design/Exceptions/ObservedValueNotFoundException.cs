namespace Foundry.Domain.Design;

/// <summary>
/// Refusal of a promotion or a discard of a value the team space's traffic does not propose to its dictionaries (E4.7):
/// unknown, observed in too few exchanges, held by its dictionary already, discarded already, out of bounds, or observed
/// by another team space (§11 Isolation). Names the field and the value as they were asked for, none when the request
/// named none; the entry point picks the message and how it shows an absent one.
/// </summary>
public sealed class ObservedValueNotFoundException(string? field, string? value) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ObservedValueNotFound";

    /// <summary>The field asked for; none when the request named none.</summary>
    public string? Field { get; } = field;

    /// <summary>The value asked for; none when the request named none.</summary>
    public string? Value { get; } = value;
}
