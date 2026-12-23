namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the compiler could not read these projects or files to the end and found no line the migration touches (FR-505): it is told
/// as a failure, never as « nothing touched ».
/// </summary>
public sealed class ConsumerNotReadException(IReadOnlyList<UnreadPlace> places) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ConsumerNotRead";

    public IReadOnlyList<UnreadPlace> Places { get; } = places;
}
