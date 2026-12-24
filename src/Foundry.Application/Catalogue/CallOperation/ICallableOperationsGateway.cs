using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="CallOperationUseCase"/> and <see cref="CallRecetteOperationUseCase"/>: an operation of the version in force of an API, as the catalogue of the Foundry
/// instance serves its page to the person, with their identity (FR-501): the command sees no more than the page. An API the
/// catalogue does not serve to them is refused by the instance as one that does not exist.
/// </summary>
public interface ICallableOperationsGateway
{
    /// <summary>
    /// The operation of that name; <see cref="OperationNotFoundException"/> when the version in force names none so,
    /// <see cref="DeclaredResponsesUnknownException"/> when the instance does not know which responses it declares,
    /// <see cref="DeclaredResponsesNotServedException"/> when it is too old to serve them,
    /// <see cref="CatalogueAnswerUnreadableException"/> when the answer is no page of an API.
    /// </summary>
    Task<ServedOperation> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken);
}

/// <summary>The operation served, and the API it belongs to: its owner and its mock.</summary>
public sealed record ServedOperation(CallableApi Api, CallableOperation Operation)
{
    /// <summary>How the contract gives access to the operation, which a call on a recette alone asks (FR-502).</summary>
    public DeclaredAccesses Accesses { get; init; } = DeclaredAccesses.Unknown;
}
