using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="CountTokenCallCommand"/> (NFR-A04) before the storage of the tokens is read, so that neither calls at once nor calls left
/// halfway read it more often than the limit. A call whose token is then refused is given back (<see cref="GiveBackTokenCallUseCase"/>).
/// </summary>
public sealed class CountTokenCallUseCase(ITokenCallsGateway calls)
{
    /// <exception cref="TooManyTokenCallsException">The minute of this token is full.</exception>
    public void Handle(CountTokenCallCommand command) => calls.Count(command.Call);
}
