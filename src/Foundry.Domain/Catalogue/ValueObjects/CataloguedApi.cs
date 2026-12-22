using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An API of the internal view of the catalogue, as a person discovers it from the command line (FR-501): who owns it, and how it is served.</summary>
public sealed record CataloguedApi(ApiOwner Owner, ApiProtocol Protocol);
