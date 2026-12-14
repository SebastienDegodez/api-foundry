namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E2.10, E2.13): the minimal patch that brings one API's contract in line
/// with its traffic, as plain records (the same shape as a correction). Synchronous while the Proposal and decision use
/// cases that call it are. Implemented by ContractUpdateAnswers.
/// </summary>
public interface IContractUpdates
{
    ContractCorrectionViewModel Update(UpdateContractToTrafficQuery query);
}
