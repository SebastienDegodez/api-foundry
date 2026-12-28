using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AgentCards;

/// <summary>A catalogue whose APIs are served by no agent.</summary>
internal sealed class NoAgentCards : IKeptAgentCardsGateway
{
    internal static readonly NoAgentCards Instance = new();

    public Task<KeptAgentCard> OfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult(KeptAgentCard.None);

    public Task<IReadOnlyDictionary<ApiName, PublishedAgentCard>> PublishedAmongAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<ApiName, PublishedAgentCard>>(new Dictionary<ApiName, PublishedAgentCard>());
}
