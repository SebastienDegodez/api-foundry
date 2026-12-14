namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E2.10, E2.13): the minimal patch that brings one API's contract in line
/// with its traffic, as plain records (the same shape as a correction). Asynchronous: it reads the traffic and the sources. Implemented by ContractUpdateAnswers.
/// </summary>
public interface IContractUpdates
{
    ValueTask<ContractCorrectionViewModel> UpdateAsync(UpdateContractToTrafficQuery query, CancellationToken cancellationToken);
}
