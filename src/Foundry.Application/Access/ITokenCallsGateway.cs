using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Port: the calls each personal token made on this replica in the current minute of the clock (NFR-A04). Each replica counts its own.</summary>
public interface ITokenCallsGateway
{
    /// <summary>Takes a place for this call in its minute, in one step whatever the calls at once.</summary>
    /// <exception cref="TooManyTokenCallsException">The minute is full: the call takes no place.</exception>
    void Count(TokenCall call);

    /// <summary>Frees the place this call took, unless its minute is over; a token without any call left is forgotten.</summary>
    void GiveBack(TokenCall call);
}
