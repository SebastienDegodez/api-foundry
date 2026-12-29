using Foundry.Api.Proposals;
using Foundry.Application.Access;

namespace Foundry.Api.Security;

/// <summary>Forgets every hour the calls of the agents kept long enough (A6.11). Every replica runs it; forgetting what is forgotten does nothing.</summary>
internal sealed partial class AgentCallsPurge(ForgetAgentCallsUseCase forget, TimeProvider clock, ILogger<AgentCallsPurge> logger)
    : PeriodicRounds((pass, stopping) => forget.HandleAsync(new ForgetAgentCallsCommand(pass), stopping), TimeSpan.FromHours(1), clock)
{
    protected override void Failed(Guid passId, string failure, string reason) => LogRoundFailed(logger, passId, failure, reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The old calls of the agents could not be deleted ({PassId}), the next round tries again: {Failure}: {Reason}")]
    private static partial void LogRoundFailed(ILogger logger, Guid passId, string failure, string reason);
}
