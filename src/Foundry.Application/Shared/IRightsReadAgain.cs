namespace Foundry.Application.Shared;

/// <summary>
/// The rights of the user, read again at this very moment. <see cref="IUserAuthorization"/> reads the roles once, when the request starts: a use
/// case that then waits for a lock asks them again under it. The groups are still those of the session.
/// </summary>
public interface IRightsReadAgain
{
    /// <summary>The same port, for the same user, with the roles in force now: those in a team space archived now give nothing.</summary>
    Task<IUserAuthorization> ReadAsync(CancellationToken cancellationToken);
}
