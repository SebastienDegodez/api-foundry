namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the opening of a contract correction's pull request says what went wrong after the forge opened it (the
/// Java <c>System.Logger</c> of <c>ContractChangeTrace</c>); the opening stands. It names the contract file and the
/// failure's message, worded by <see cref="ContractChangeLogTexts"/>.
/// </summary>
public interface IContractChangeLog
{
    /// <summary>The journal could not keep the pull request opened.</summary>
    void JournalNotKept(string file, string? failure);
}
