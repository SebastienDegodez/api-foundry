using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the « Changements » page of an API, by its name, as the last pass of the projection kept it: each version
/// proposed before its merge compared with the version in force, each change with the verdict of <c>diff.classifier
/// v1</c> (FR-301, NFR-03).
/// </summary>
public sealed record ReadApiChangesQuery(ApiName Api);
