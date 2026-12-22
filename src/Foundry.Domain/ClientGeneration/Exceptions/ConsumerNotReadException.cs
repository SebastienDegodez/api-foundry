namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the compiler could not read these projects to the end and found no line the migration touches (FR-505): it is told
/// as a failure, never as « nothing touched ».
/// </summary>
public sealed class ConsumerNotReadException(IReadOnlyList<RepositoryPath> projects) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ConsumerNotRead";

    public IReadOnlyList<RepositoryPath> Projects { get; } = projects;
}
