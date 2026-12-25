using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the « Changements » page of an API, by its name, as the last pass of the projection kept it: each version
/// proposed before its merge compared with the version in force, each change with the verdict of <c>diff.classifier
/// v1</c> (FR-301, NFR-03); with <see cref="Since"/>, what came into force since that version instead.
/// </summary>
public sealed record ReadApiChangesQuery(ApiName Api)
{
    /// <summary>
    /// The version the reader uses, as they write it (<c>2.3.0</c>, <c>v2.3.0</c>, spaces around it): only the changes that came into
    /// force since; none for the whole page. A blank one is a version Foundry does not know.
    /// </summary>
    public string? Since { get; init; }
}
