using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>Stub.</summary>
public sealed class CheckApiSeenUseCase(IKeptCatalogueGateway catalogue, IUserAuthorization authorization)
{
    public Task HandleAsync(CheckApiSeenQuery query, CancellationToken cancellationToken)
    {
        _ = (catalogue, authorization, query);
        return Task.CompletedTask;
    }
}
