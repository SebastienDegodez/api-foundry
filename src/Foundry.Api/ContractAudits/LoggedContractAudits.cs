using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The audit log of the HTTP host (the Java <c>System.Logger</c> of <c>AuditContractsHandler</c>): the contract left out
/// and why, structured arguments of the entry; the key arrives with its control characters escaped.
/// </summary>
internal sealed partial class LoggedContractAudit(ILogger<LoggedContractAudit> logger) : IContractAuditLog
{
    public void LeftOut(string key, string reason) => LogLeftOut(logger, key, reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Left the contract {Contract} out of the audit: {Reason}")]
    private static partial void LogLeftOut(ILogger logger, string contract, string reason);
}

/// <summary>
/// The contract changes log of the HTTP host (the Java <c>System.Logger</c> of <c>ContractChangeTrace</c>): a pull request
/// opened that the journal could not keep, worded by <see cref="ContractChangeLogTexts"/>.
/// </summary>
internal sealed partial class LoggedContractChanges(ILogger<LoggedContractChanges> logger) : IContractChangeLog
{
    public void JournalNotKept(string file, string? failure) => LogNotKept(logger, ContractChangeLogTexts.JournalNotKept(file, failure));

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Entry}")]
    private static partial void LogNotKept(ILogger logger, string entry);
}
