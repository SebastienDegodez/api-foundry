using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// Reads what the score of a contract judges in an AsyncAPI 2.x or 3.x document (Anti-Corruption Layer), within the limits of
/// every contract (<see cref="OpenApi.ContractGuard"/>): its messages (<see cref="DeclaredMessages"/>), their fields
/// (<see cref="DeclaredEventFields"/>), and how they travel (<see cref="DeclaredExchange"/>). A contract that refers to another
/// document is not read. No criterion is applied here.
/// </summary>
internal static class AsyncApiContractReadings
{
    internal static ContractToScore? Read(string content, CancellationToken cancellationToken)
    {
        if (EventDocument.Of(content) is not { } document || document.References.Leaving() is not null)
        {
            return null;
        }

        var routes = DeclaredRoutes.Of(document);
        return new ContractToScore(
            new EventContract(
                new EventMessages(DeclaredMessages.Of(document, routes, cancellationToken), DeclaredEventFields.Of(document, routes)),
                DeclaredExchange.Of(document, routes)),
            document.References.HasBroken());
    }

    /// <summary>Why an AsyncAPI document was not read: the other document it refers to; none for a text that is no AsyncAPI document.</summary>
    internal static ContractFlaw? Flaw(string content) =>
        EventDocument.Of(content)?.References.Leaving() is { } reference ? new ContractFlaw(null, reference) : null;
}
