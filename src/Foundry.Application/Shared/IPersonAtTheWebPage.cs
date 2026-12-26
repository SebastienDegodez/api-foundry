namespace Foundry.Application.Shared;

/// <summary>
/// The person themselves, signed in to the web page of Foundry, for a command that commits a team or the instance in their name. In
/// <c>Shared</c>, as <see cref="IKnownTeamSpaces"/>, and served by Access, for the same reason.
/// </summary>
public interface IPersonAtTheWebPage
{
    /// <summary>
    /// Their name; none for a call made with a personal token, by an agent or by a partner, that does not come from the web page, or whose
    /// identity has no address its provider verified, as that of a pipeline or of a service account.
    /// </summary>
    string? Name();
}
