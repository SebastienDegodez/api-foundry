using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerOpenings;

/// <summary>No API has a recette address.</summary>
internal sealed class NoRecettes : IKeptRecettesGateway
{
    public static NoRecettes Instance { get; } = new();

    public Task<RecetteDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(RecetteDecisions.Of([]));

    public Task<IReadOnlyList<ApiRecetteDecision>> AboutAsync(IReadOnlySet<ApiName> apis, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApiRecetteDecision>>([]);
}
