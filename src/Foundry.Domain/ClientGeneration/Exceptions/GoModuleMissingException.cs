namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The project the Go client is asked in has no <c>go.mod</c> that names its module (FR-410): the code of the client could not
/// import its own packages. Nothing is written.
/// </summary>
public sealed class GoModuleMissingException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "GoModuleMissing";
}
