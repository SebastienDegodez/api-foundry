using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Refusal: no team owns the API, or Foundry cannot tell which one: its mock is not shown, so it is not called (A4.2, FR-501).</summary>
public sealed class ApiWithoutOwnerException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiWithoutOwner";

    public ApiName Api { get; } = api;
}
