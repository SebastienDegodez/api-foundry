using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ListCallableOperationsUseCase"/>: the operations of the version in force of an API, as the Foundry
/// instance serves the page of the API to the person, with their identity (FR-501). An API it does not serve to them is
/// refused by the instance as one that does not exist.
/// </summary>
public interface IOperationSignaturesGateway
{
    /// <summary>The API and its operations; <see cref="OperationFieldsNotServedException"/> when the instance is too old to serve their fields, <see cref="CatalogueAnswerUnreadableException"/> when the answer is no page of an API.</summary>
    Task<ServedSignatures> ServedAsync(ApiName api, CancellationToken cancellationToken);
}

/// <summary>The API served, its version in force, and its operations in the order of the contract.</summary>
public sealed record ServedSignatures(ApiVersion Version, CataloguedApi Api, IReadOnlyList<GroupedSignature> Operations);

/// <summary>An operation served, and its group, the first tag of the contract; none when it gives none.</summary>
public sealed record GroupedSignature(string? Group, OperationSignature Signature);
