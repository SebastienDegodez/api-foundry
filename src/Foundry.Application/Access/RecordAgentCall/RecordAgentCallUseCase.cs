namespace Foundry.Application.Access;

/// <summary>Handles <see cref="RecordAgentCallCommand"/> (A6.11): each call is kept, those refused too.</summary>
public sealed class RecordAgentCallUseCase(IAgentHistoryGateway history)
{
    public Task HandleAsync(RecordAgentCallCommand command, CancellationToken cancellationToken) => history.KeepAsync(command.Agent, command.Entry, cancellationToken);
}
