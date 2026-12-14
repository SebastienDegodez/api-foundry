using Foundry.Api.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Security;

/// <summary>
/// The caller as the journals and the team folder name them (E1.5, E1.13, E4.7): the name of their identity
/// (<c>preferred_username</c>). An identity that carries none, such as some service accounts' tokens, is refused with
/// <c>MalformedRequest</c> naming that claim: a decision is never journaled without the name of who made it.
/// </summary>
internal static class CallerName
{
    public const string Claim = "preferred_username";

    public static Reviewer Of(HttpContext context) =>
        context.User.Identity?.Name is { } name && !string.IsNullOrWhiteSpace(name) ? new Reviewer(name) : throw new MalformedRequestException(Claim);
}
