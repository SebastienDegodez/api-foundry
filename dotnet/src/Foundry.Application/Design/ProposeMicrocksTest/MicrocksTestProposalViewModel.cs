namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="ProposeMicrocksTestUseCase"/> (E2.10): the API and operation to test, the Microcks service and
/// the address of Microcks' test launcher for it; the contract is never changed. Foundry runs nothing (principle 7).
/// </summary>
public sealed record MicrocksTestProposalViewModel(
    string ApiName, string ApiVersion, string Operation, string Service, string Address, bool ContractChanged);
