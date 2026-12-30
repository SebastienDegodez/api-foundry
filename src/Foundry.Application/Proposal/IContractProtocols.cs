using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: « Does the contract this proposal is designed from describe calls (OpenAPI), messages (AsyncAPI) or a GraphQL API? » (E1.11).
/// Infrastructure answers it from the text of the contract.
/// </summary>
public interface IContractProtocols
{
    /// <summary>For a reader that does not tell them apart: every contract describes calls.</summary>
    static readonly IContractProtocols CallsOnly = new CallsOnlyProtocols();

    ContractProtocol Of(SourceContract contract);
}

/// <summary>What the examples of a proposal are of: calls, messages, or the queries and mutations of a GraphQL API.</summary>
public enum ContractProtocol
{
    Rest,
    Events,
    GraphQl,
    Grpc,
}

internal sealed class CallsOnlyProtocols : IContractProtocols
{
    public ContractProtocol Of(SourceContract contract) => ContractProtocol.Rest;
}
