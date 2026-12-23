using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Refusal: the catalogue has not read yet how the contract gives access (FR-502), as it was kept before it read it, or as it no
/// longer reads that contract. The next pass of the catalogue that reads the contract keeps it.
/// </summary>
public sealed class RecetteAccessUnknownException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RecetteAccessUnknown";

    public ApiName Api { get; } = api;
}
