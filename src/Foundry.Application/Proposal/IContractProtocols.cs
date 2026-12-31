using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: « Does the contract this proposal is designed from describe messages (AsyncAPI) instead of calls (OpenAPI)? » (E1.11).
/// Infrastructure answers it from the text of the contract.
/// </summary>
public interface IContractProtocols
{
    /// <summary>For a reader that does not tell them apart: every contract describes calls.</summary>
    static readonly IContractProtocols CallsOnly = new CallsOnlyProtocols();

    bool DescribesMessages(SourceContract contract);
}

internal sealed class CallsOnlyProtocols : IContractProtocols
{
    public bool DescribesMessages(SourceContract contract) => false;
}
