using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: write the « public » view of the catalogue again (A5.2), after a pass of the projection or a decision on the
/// visibility of an API, under the identifier of the pass, or of the decision, the caller gives.
/// </summary>
public sealed record ProjectPublicCatalogueCommand(PassId Pass);
