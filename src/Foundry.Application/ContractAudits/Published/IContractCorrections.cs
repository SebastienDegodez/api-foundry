namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E1.9, E1.15): the corrected version of an audited contract, as plain
/// records (its path, its current and revised text, its repository branch, one correction per finding). Synchronous while
/// the Proposal and decision use cases that call it are. Implemented by ContractCorrectionAnswers.
/// </summary>
public interface IContractCorrections
{
    /// <summary>Refuses what the audit of the contract refuses (not audited, a secondary source, no longer found, Microcks unavailable).</summary>
    ContractCorrectionViewModel Correct(CorrectContractQuery query);
}
