using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Foundry.Api.TeamSpace;

/// <summary>
/// The caller's team folder as the Context and Settings screens edit it (E5.3, E4.2, E4.7, PRD §19, <c>/api/team-folder</c>):
/// its dictionaries, its confidence threshold, the learned values it promotes into its memory, the values of its traffic it
/// promotes into the dictionary they are proposed to, its pull request language and retention; for each, the preview of the
/// pull request with the flags of its no-secret check (E1.10), and its opening onto a repository the team space reaches
/// (201, its address as <c>Location</c>). Nothing is written in the team folder: every change leaves as a pull request.
/// </summary>
internal static class TeamFolderEndpoints
{
    private const string GitHub = "github";

    public static RouteGroupBuilder MapTeamFolder(this RouteGroupBuilder api)
    {
        var folder = api.MapGroup("/team-folder");
        folder.MapGet("", (HttpContext context, CallerTeamSpace caller, RetrieveTeamFolderUseCase retrieve, CancellationToken cancellation) =>
            retrieve.HandleAsync(new RetrieveTeamFolderQuery(caller.Of(context)), cancellation));
        folder.MapGet("/settings", (HttpContext context, CallerTeamSpace caller, RetrieveSpaceSettingsUseCase settings, CancellationToken cancellation) =>
            settings.HandleAsync(new RetrieveSpaceSettingsQuery(caller.Of(context)), cancellation));

        folder.MapPost("/dictionaries/{name}/preview", (string name, DictionaryInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), new DictionaryEdit(name, input?.Text ?? string.Empty)));
        folder.MapPost("/dictionaries/{name}/pull-request", (string name, DictionaryInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open) =>
            Open(open, TeamFolderCaller.Of(context, caller), new DictionaryEdit(name, input?.Text ?? string.Empty), input?.Forge, input?.Repository, input?.Base));
        folder.MapPost("/confidence-threshold/preview", (ThresholdInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), new ConfidenceThresholdEdit(input?.Threshold ?? string.Empty)));
        folder.MapPost("/confidence-threshold/pull-request", (ThresholdInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open) =>
            Open(open, TeamFolderCaller.Of(context, caller), new ConfidenceThresholdEdit(input?.Threshold ?? string.Empty), input?.Forge, input?.Repository, input?.Base));
        folder.MapPost("/memory/preview", (MemoryInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), Promotion(input)));
        folder.MapPost("/memory/pull-request", (MemoryInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open) =>
            Open(open, TeamFolderCaller.Of(context, caller), Promotion(input), input?.Forge, input?.Repository, input?.Base));
        folder.MapPost("/dictionary-value/preview", (MemoryInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview, ListDictionaryProposalsUseCase proposals) =>
        {
            var who = TeamFolderCaller.Of(context, caller);
            return Preview(preview, who, Addition(proposals, who, input));
        });
        folder.MapPost("/dictionary-value/pull-request", (MemoryInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open, ListDictionaryProposalsUseCase proposals) =>
        {
            var who = TeamFolderCaller.Of(context, caller);
            return Open(open, who, Addition(proposals, who, input), input?.Forge, input?.Repository, input?.Base);
        });
        folder.MapPost("/settings/preview", (SettingsInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), new SpaceSettingsEdit(input?.Language, input?.RetentionDays)));
        folder.MapPost("/settings/pull-request", (SettingsInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open) =>
            Open(open, TeamFolderCaller.Of(context, caller), new SpaceSettingsEdit(input?.Language, input?.RetentionDays), input?.Forge, input?.Repository, input?.Base));
        return api;
    }

    private static MemoryPromotion Promotion(MemoryInput? input) => new(input?.Field ?? string.Empty, input?.Value ?? string.Empty);

    /// <summary>
    /// The addition of a value observed in traffic to the dictionary it is proposed to; <c>ObservedValueNotFound</c> when none
    /// proposes it, before any pull request is prepared (E4.7).
    /// </summary>
    private static DictionaryAddition Addition(ListDictionaryProposalsUseCase proposals, TeamFolderCaller who, MemoryInput? input)
    {
        var proposed = proposals.Proposed(who.TeamSpace, input?.Field, input?.Value);
        return new DictionaryAddition(proposed.Dictionary, proposed.Value);
    }

    private static TeamFolderChangeView Preview(PreviewTeamFolderChangeUseCase preview, TeamFolderCaller who, TeamFolderEdit edit) =>
        TeamFolderChangeView.Of(preview.Handle(new PreviewTeamFolderChangeQuery(who.TeamSpace, edit, who.Author)), who.Language);

    /// <summary>The pull request opened, 201 with its address as <c>Location</c>; the forge is GitHub unless named.</summary>
    private static Created<TeamFolderPullRequestView> Open(OpenTeamFolderPullRequestUseCase open, TeamFolderCaller who, TeamFolderEdit edit, string? forge, string? repository, string? baseBranch)
    {
        // The domain refuses an absent repository or branch with the text "null".
        var opened = open.Handle(new OpenTeamFolderPullRequestCommand(who.TeamSpace, edit, who.Author,
            RepositoryBranch.Of(Forge.Named(forge ?? GitHub), repository!, baseBranch!)));
        return TypedResults.Created(opened.Address, TeamFolderPullRequestView.Of(opened));
    }

    /// <summary>Who changes the team folder: the caller's team space, the caller as the author of the change, the language they read.</summary>
    private sealed record TeamFolderCaller(TeamSpaceId TeamSpace, Reviewer Author, Language Language)
    {
        public static TeamFolderCaller Of(HttpContext context, CallerTeamSpace caller) =>
            new(caller.Of(context), new Reviewer(context.User.Identity?.Name ?? string.Empty), RequestLanguage.Of(context.Request));
    }
}
