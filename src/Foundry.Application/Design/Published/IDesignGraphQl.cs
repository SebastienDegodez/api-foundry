using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design: the operations Microcks serves for a GraphQL API, its schema and its examples, as Microcks holds them.
/// Implemented by GraphQlOfDesign. Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IDesignGraphQl
{
    /// <summary>Each by its verb then its name (<c>QUERY film</c>); none for an API Microcks does not serve as a GraphQL one.</summary>
    ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>None when Microcks holds none.</summary>
    ValueTask<PublishedImportedContractText?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The examples of each operation, and how its mock chooses among them; none when Microcks tells nothing of them.</summary>
    ValueTask<IReadOnlyList<GraphQlOperationMock>?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
