using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="DescribeOperationUseCase"/>: what the page of an operation of the version in force says of it, as the catalogue
/// of the Foundry instance serves it to the person, with their identity (P5.3). An API it does not serve to them is refused by the
/// instance as one that does not exist.
/// </summary>
public interface IOperationDescriptionsGateway
{
    /// <summary>
    /// The operation of that name; <see cref="OperationNotFoundException"/> when the version in force names none so,
    /// <see cref="CatalogueAnswerUnreadableException"/> when the answer is no page of an API.
    /// </summary>
    Task<ServedDescription> ServedAsync(ApiName api, OperationId operation, CancellationToken cancellationToken);
}

/// <summary>The operation served: the version in force and the API it belongs to, how a call of it is typed, and the fields of its request as the page gives them.</summary>
public sealed record ServedDescription(ApiVersion Version, CallableApi Api, OperationSignature Signature, IReadOnlyList<CatalogueField> Fields)
{
    /// <summary>What the contract says of the operation, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>The responses the contract declares, in its order; none when the instance does not know them.</summary>
    public IReadOnlyList<OperationAnswerViewModel>? Answers { get; init; }

    /// <summary>Whether the instance has a word for the responses, known or not: one older than the command line has none.</summary>
    public bool ServesAnswers { get; init; } = true;

    /// <summary>Whether what the contract says of the fields waits for the next pass of the catalogue.</summary>
    public bool AwaitsTexts { get; init; }
}
