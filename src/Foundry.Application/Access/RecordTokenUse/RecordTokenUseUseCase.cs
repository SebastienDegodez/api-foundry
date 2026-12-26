namespace Foundry.Application.Access;

/// <summary>Handles <see cref="RecordTokenUseCommand"/> (A6.4): at most one use an hour is kept for each token, whatever the replicas it called.</summary>
public sealed class RecordTokenUseUseCase(ITokenUsesGateway uses)
{
    public Task HandleAsync(RecordTokenUseCommand command, CancellationToken cancellationToken) => uses.KeepAsync(command.Use, cancellationToken);
}
