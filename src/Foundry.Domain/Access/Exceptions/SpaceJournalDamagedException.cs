namespace Foundry.Domain.Access;

/// <summary>
/// Refusal: a line of the journal of the team spaces cannot be read, not even the identifier it holds, so no identifier is known
/// to be free (A2.2). Everything but a creation goes on until an operator repairs the line.
/// </summary>
public sealed class SpaceJournalDamagedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceJournalDamaged";
}
