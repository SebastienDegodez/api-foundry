namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: this API is assigned to this very team space already (A4.1), so nothing is recorded again.</summary>
public sealed class ApiAlreadyAssignedException(ApiAssignment subject) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiAlreadyAssigned";

    public ApiAssignment Subject { get; } = subject;
}
