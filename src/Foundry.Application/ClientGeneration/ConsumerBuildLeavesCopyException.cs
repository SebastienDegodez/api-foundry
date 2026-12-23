namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: a project names, for what its build writes or for a project it references, a place out of the copy Foundry compiles
/// (FR-505): building it could write in the consumer's repository, so nothing is built.
/// </summary>
public sealed class ConsumerBuildLeavesCopyException(string project, string place) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ConsumerBuildLeavesCopy";

    /// <summary>The project, from the folder the command runs in.</summary>
    public string Project { get; } = project;

    /// <summary>The place, as the project gives it once evaluated.</summary>
    public string Place { get; } = place;
}
