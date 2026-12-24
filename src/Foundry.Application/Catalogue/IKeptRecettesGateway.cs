using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the decisions on the recette addresses, as the owner teams recorded them (FR-502), as the page of an API and the journal of a team read them.</summary>
public interface IKeptRecettesGateway
{
    /// <summary>The decisions of this API, in the order they were recorded; none before the first one.</summary>
    Task<RecetteDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The decisions of these APIs, in the order they were recorded.</summary>
    Task<IReadOnlyList<ApiRecetteDecision>> AboutAsync(IReadOnlySet<ApiName> apis, CancellationToken cancellationToken);
}
