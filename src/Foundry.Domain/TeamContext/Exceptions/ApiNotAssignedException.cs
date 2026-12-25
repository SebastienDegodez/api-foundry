using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: this API is assigned to no team space (A4.1), so there is nothing to withdraw.</summary>
public sealed class ApiNotAssignedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiNotAssigned";

    public ApiName Api { get; } = api;
}
