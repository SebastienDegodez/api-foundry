using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="CallRecetteOperationUseCase"/> (FR-502, NFR-04): sends a request, which carries the secret of the person,
/// to the recette of an API, at the address of the call the domain decided (<see cref="RecetteCall"/>) and nowhere else, not
/// even where the recette redirects, and brings back its answer as it is. A request
/// other than a <c>GET</c> or a <c>HEAD</c> leaves once at most. Throws <see cref="RecetteUnreachableException"/> when the recette
/// gives no answer, <see cref="OperationCanceledException"/> when the person stops the command before it comes.
/// </summary>
public interface IRecettesGateway
{
    /// <summary>The answer of the recette to this request, sent to <see cref="RecetteCall.Address"/> of <paramref name="call"/>.</summary>
    Task<MockAnswer> SendAsync(RecetteCall call, MockRequest request, CancellationToken cancellationToken);
}
