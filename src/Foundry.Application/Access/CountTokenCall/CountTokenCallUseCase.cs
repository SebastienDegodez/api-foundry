namespace Foundry.Application.Access;

/// <summary>Handles <see cref="CountTokenCallCommand"/> (NFR-A04).</summary>
public sealed class CountTokenCallUseCase(ITokenCallsGateway calls, TimeProvider clock)
{
    public void Handle(CountTokenCallCommand command) => _ = (calls.Count(command.Token), clock);
}
