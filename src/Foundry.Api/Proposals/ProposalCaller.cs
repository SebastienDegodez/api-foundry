using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// Who asks, as the proposal routes need it: the team space they work in (<see cref="CallerTeamSpace"/>), their name as
/// the reviewer journaled with each decision (the identity's name), and the language they read.
/// </summary>
internal sealed record ProposalCaller(TeamSpaceId TeamSpace, Reviewer Reviewer, Language Language)
{
    public static ProposalCaller Of(HttpContext context, CallerTeamSpace caller) =>
        new(caller.Of(context), new Reviewer(context.User.Identity?.Name ?? string.Empty), RequestLanguage.Of(context.Request));
}
