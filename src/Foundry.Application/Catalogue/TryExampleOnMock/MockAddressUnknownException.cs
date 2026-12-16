using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: Foundry knows no address of Microcks (<c>foundry.microcks.url</c>), so no mock of the API to try an example on
/// (FR-105, EP-001-S08); the page then offers no trial.
/// </summary>
public sealed class MockAddressUnknownException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MockAddressUnknown";

    public ApiName Api { get; } = api;
}
