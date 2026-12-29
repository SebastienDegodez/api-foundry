namespace Foundry.Application.Access;

/// <summary>Handles <see cref="RecordAgentUseCommand"/> (A6.10): at most one use an hour is kept for each agent, whatever the replicas it called.</summary>
public sealed class RecordAgentUseUseCase(IAgentUsesGateway uses)
{
    public Task HandleAsync(RecordAgentUseCommand command, CancellationToken cancellationToken) => uses.KeepAsync(command.Use, cancellationToken);
}
