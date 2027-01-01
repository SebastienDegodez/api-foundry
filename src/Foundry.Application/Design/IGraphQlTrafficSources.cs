using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what binds the traffic of a team space to its GraphQL APIs and reads it (E2.3, E2.4), beside <see cref="ITrafficDesignSources"/>:
/// the APIs Microcks serves with their owner and their labels, their schemas, and the text of a query. The adapter forwards each read and
/// owns no rule: <see cref="GraphQlTraffic"/> decides from what is read.
/// </summary>
public interface IGraphQlTrafficSources
{
    /// <summary>Every API Microcks serves, whatever its protocol; refused with <c>MicrocksUnavailableException</c> while it does not answer.</summary>
    ValueTask<IReadOnlyList<OwnedApi>> ServedApisAsync(CancellationToken cancellationToken);

    /// <summary>The schema of this API; none when Microcks holds none.</summary>
    ValueTask<ContractDocument?> SchemaOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The GraphQL API this document describes; none when it describes another kind of API, or when Foundry cannot read it.</summary>
    ValueTask<GraphQlContract?> ReadAsync(ContractDocument document, CancellationToken cancellationToken);

    /// <summary>What a query asks once its variables are given; the reason for a text Foundry does not read. Never a failure: the text is untrusted.</summary>
    CallReading<AskedGraphQl> Asked(SentGraphQl sent);
}
