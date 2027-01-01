using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (FR-204): the contract in force of an API word for word, so that another context keeps a change
/// of it. Implemented by <c>WrittenContracts</c> of the catalogue.
/// </summary>
public interface IWrittenContracts
{
    /// <summary>
    /// The OpenAPI or the AsyncAPI contract in force of the API, as Microcks imported it, its comments included, for a person of these teams;
    /// refused with <see cref="NoContractInForceException"/> for an API they do not see, without owner, of another protocol or whose contract is
    /// only proposed, and with <see cref="ContractInForceUnreadableException"/> when Microcks holds none or does not answer.
    /// </summary>
    Task<WrittenContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}

/// <summary>The contract in force of an API: its name and version, and its text.</summary>
public sealed record WrittenContract(ApiIdentity Api, string Content);
