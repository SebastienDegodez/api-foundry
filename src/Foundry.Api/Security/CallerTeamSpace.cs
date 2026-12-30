using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// The team space of the current request (§11 Isolation, PRD H12): the <c>Foundry-Team-Space</c> header names the one the
/// caller works in; without it, the caller's only team space. Which team spaces are the caller's is the user's rights
/// (<see cref="IUserAuthorization"/>), the same reading the use cases check: this class only chooses among them.
/// </summary>
internal sealed class CallerTeamSpace(IUserAuthorization authorization)
{
    public const string Header = "Foundry-Team-Space";

    /// <summary>
    /// The team space the request works in; refused when the caller does not belong to the one they name, or names none
    /// while belonging to none or several.
    /// </summary>
    public TeamSpaceId Of(HttpContext context) =>
        WorkingIn(context) ?? throw Refusal(context);

    /// <summary>
    /// The team space the caller works in: the one the header names, when they belong to it; without header, their only
    /// team space; none otherwise, where <see cref="Of"/> refuses. A page shows it without depending on it (the team
    /// context of « Connecter un agent »).
    /// </summary>
    public TeamSpaceId? WorkingIn(HttpContext context)
    {
        var teamSpaces = Teams();
        if (Named(context) is { } named)
        {
            return TeamSpaceId.IsTeamSpace(named) && teamSpaces.Contains(new TeamSpaceId(named)) ? new TeamSpaceId(named) : null;
        }

        return teamSpaces.Count == 1 ? teamSpaces[0] : null;
    }

    /// <summary>
    /// Every team space of the caller (« Mes API » of the catalogue, FR-101), each once, never the administrators' group.
    /// The <c>Foundry-Team-Space</c> header plays no part.
    /// </summary>
    public IReadOnlyList<TeamSpaceId> Teams() => authorization.TeamSpaces();

    private static string? Named(HttpContext context) =>
        context.Request.Headers.TryGetValue(Header, out var named) ? named.ToString() : null;

    private static Exception Refusal(HttpContext context) =>
        Named(context) is { } named ? new NotATeamSpaceMemberException(named) : new TeamSpaceNotChosenException();
}
