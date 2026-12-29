using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="ForgetAgentCallsCommand"/> (A6.11): past <see cref="AgentHistory.DaysKept"/> days, whether their agent still calls or not.</summary>
public sealed class ForgetAgentCallsUseCase(IAgentHistoryGateway history, TimeProvider clock)
{
    public Task HandleAsync(ForgetAgentCallsCommand command, CancellationToken cancellationToken) => history.ForgetAsync(clock.GetUtcNow(), cancellationToken);
}
