namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="GiveBackTokenCallCommand"/> (NFR-A04): a refused token has made no call, so that a token woken by its person starts with
/// its whole minute, and the tokens somebody invents fill no memory.
/// </summary>
public sealed class GiveBackTokenCallUseCase(ITokenCallsGateway calls)
{
    public void Handle(GiveBackTokenCallCommand command) => calls.GiveBack(command.Call);
}
