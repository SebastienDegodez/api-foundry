using Foundry.Api.Security;
using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// Closing a pull request where it was asked for (#1207): at the address that opened it, followed by the identifier the opening gave. That
/// identifier names it among the pull requests of its kind: the proposal or the dictionary the address names is not checked.
/// </summary>
internal static class PullRequestClosing
{
    private static readonly (string Address, PullRequestKind Kind)[] Openings =
    [
        ("/proposals/{id}/pull-request", PullRequestKind.Proposal),
        ("/audits/correction/pull-request", PullRequestKind.ContractCorrection),
        ("/traffic/divergences/contract-update/pull-request", PullRequestKind.ContractUpdate),
        ("/team-folder/dictionaries/{name}/pull-request", PullRequestKind.TeamFolder),
        ("/team-folder/confidence-threshold/pull-request", PullRequestKind.TeamFolder),
        ("/team-folder/memory/pull-request", PullRequestKind.TeamFolder),
        ("/team-folder/dictionary-value/pull-request", PullRequestKind.TeamFolder),
        ("/team-folder/settings/pull-request", PullRequestKind.TeamSettings),
    ];

    public static RouteGroupBuilder MapPullRequestClosing(this RouteGroupBuilder api)
    {
        foreach (var (opening, kind) in Openings)
        {
            api.MapDelete(opening + "/{pullRequest}", async (string pullRequest, HttpContext context, CallerTeamSpace caller, ClosePullRequestUseCase close, IHostApplicationLifetime lifetime) =>
            {
                await close.HandleAsync(new ClosePullRequestCommand(caller.Of(context), kind, new PullRequestId(pullRequest)), lifetime.ApplicationStopping);
                return TypedResults.NoContent();
            });
        }

        return api;
    }
}
