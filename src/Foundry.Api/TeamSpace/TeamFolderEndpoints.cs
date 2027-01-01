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

    /// <summary>The whole text of a dictionary: as long as a file of the team folder Foundry reads.</summary>
    private static readonly LongText LongestDictionary = new("text", 1024 * 1024);

    public static RouteGroupBuilder MapTeamFolder(this RouteGroupBuilder api)
    {
        var folder = api.MapGroup("/team-folder");
        folder.MapGet("", (HttpContext context, CallerTeamSpace caller, RetrieveTeamFolderUseCase retrieve, CancellationToken cancellation) =>
            retrieve.HandleAsync(new RetrieveTeamFolderQuery(caller.Of(context)), cancellation));
        folder.MapGet("/settings", (HttpContext context, CallerTeamSpace caller, RetrieveSpaceSettingsUseCase settings, CancellationToken cancellation) =>
            settings.HandleAsync(new RetrieveSpaceSettingsQuery(caller.Of(context)), cancellation));

        folder.MapPost("/dictionaries/{name}/preview", (string name, DictionaryInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview, CancellationToken cancellation) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), new DictionaryEdit(name, Text(input)), cancellation)).WithMetadata(LongestDictionary);
        folder.MapPost("/dictionaries/{name}/pull-request", (string name, DictionaryInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open, RetrieveOpenedTeamFolderPullRequestUseCase retrieve, IHostApplicationLifetime lifetime) =>
            Open(new(open, retrieve, context.RequestAborted), TeamFolderCaller.Of(context, caller), new DictionaryEdit(name, Text(input)), input?.Forge, input?.Repository, input?.Base, lifetime.ApplicationStopping)).TakesAnIdempotencyKey().WithMetadata(LongestDictionary);
        folder.MapPost("/confidence-threshold/preview", (ThresholdInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview, CancellationToken cancellation) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), Threshold(input), cancellation));
        folder.MapPost("/confidence-threshold/pull-request", (ThresholdInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open, RetrieveOpenedTeamFolderPullRequestUseCase retrieve, IHostApplicationLifetime lifetime) =>
            Open(new(open, retrieve, context.RequestAborted), TeamFolderCaller.Of(context, caller), Threshold(input), input?.Forge, input?.Repository, input?.Base, lifetime.ApplicationStopping)).TakesAnIdempotencyKey();
        folder.MapPost("/memory/preview", (MemoryInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview, CancellationToken cancellation) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), Promotion(input), cancellation));
        folder.MapPost("/memory/pull-request", (MemoryInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open, RetrieveOpenedTeamFolderPullRequestUseCase retrieve, IHostApplicationLifetime lifetime) =>
            Open(new(open, retrieve, context.RequestAborted), TeamFolderCaller.Of(context, caller), Promotion(input), input?.Forge, input?.Repository, input?.Base, lifetime.ApplicationStopping)).TakesAnIdempotencyKey();
        folder.MapPost("/dictionary-value/preview", async (MemoryInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview, ListDictionaryProposalsUseCase proposals, CancellationToken cancellation) =>
        {
            var who = TeamFolderCaller.Of(context, caller);
            return await Preview(preview, who, await Addition(proposals, who, input, cancellation), cancellation);
        });
        folder.MapPost("/dictionary-value/pull-request", async (MemoryInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open, RetrieveOpenedTeamFolderPullRequestUseCase retrieve, ListDictionaryProposalsUseCase proposals, IHostApplicationLifetime lifetime) =>
        {
            var who = TeamFolderCaller.Of(context, caller);
            return await Open(new(open, retrieve, context.RequestAborted), who, await Addition(proposals, who, input, context.RequestAborted), input?.Forge, input?.Repository, input?.Base, lifetime.ApplicationStopping);
        }).TakesAnIdempotencyKey();
        folder.MapPost("/settings/preview", (SettingsInput? input, HttpContext context, CallerTeamSpace caller, PreviewTeamFolderChangeUseCase preview, CancellationToken cancellation) =>
            Preview(preview, TeamFolderCaller.Of(context, caller), new SpaceSettingsEdit(input?.Language, input?.RetentionDays), cancellation));
        folder.MapPost("/settings/pull-request", (SettingsInput? input, HttpContext context, CallerTeamSpace caller, OpenTeamFolderPullRequestUseCase open, RetrieveOpenedTeamFolderPullRequestUseCase retrieve, IHostApplicationLifetime lifetime) =>
            Open(new(open, retrieve, context.RequestAborted), TeamFolderCaller.Of(context, caller), new SpaceSettingsEdit(input?.Language, input?.RetentionDays), input?.Forge, input?.Repository, input?.Base, lifetime.ApplicationStopping)).TakesAnIdempotencyKey();
        return api;
    }

    /// <summary>The text of a dictionary edit: <c>MalformedRequest</c> naming <c>text</c> when the body has none (an empty text is one).</summary>
    private static string Text(DictionaryInput? input)
    {
        MalformedRequestException.RequireNamed(("text", input?.Text));
        return input!.Text!;
    }

    /// <summary>The threshold edited: <c>MalformedRequest</c> naming <c>threshold</c> when the body has none.</summary>
    private static ConfidenceThresholdEdit Threshold(ThresholdInput? input)
    {
        MalformedRequestException.RequireNamed(("threshold", input?.Threshold));
        return new ConfidenceThresholdEdit(input!.Threshold!);
    }

    /// <summary>The learned value promoted: <c>MalformedRequest</c> naming <c>field</c> or <c>value</c> when the body leaves it out.</summary>
    private static MemoryPromotion Promotion(MemoryInput? input)
    {
        MalformedRequestException.RequireNamed(("field", input?.Field), ("value", input?.Value));
        return new MemoryPromotion(input!.Field!, input.Value!);
    }

    /// <summary>
    /// The addition of a value observed in traffic to the dictionary it is proposed to; <c>ObservedValueNotFound</c> when none
    /// proposes it, before any pull request is prepared (E4.7).
    /// </summary>
    private static async Task<DictionaryAddition> Addition(
        ListDictionaryProposalsUseCase proposals, TeamFolderCaller who, MemoryInput? input, CancellationToken cancellation)
    {
        var proposed = await proposals.ProposedAsync(who.TeamSpace, input?.Field, input?.Value, cancellation);
        return new DictionaryAddition(proposed.Dictionary, proposed.Value);
    }

    private static async Task<TeamFolderChangeView> Preview(PreviewTeamFolderChangeUseCase preview, TeamFolderCaller who, TeamFolderEdit edit,
        CancellationToken cancellation) =>
        TeamFolderChangeView.Of(await preview.HandleAsync(new PreviewTeamFolderChangeQuery(who.TeamSpace, edit, who.Author), cancellation), who.Language);

    /// <summary>
    /// The pull request opened, 201 with its address as <c>Location</c>; the forge is GitHub unless named. The command opens
    /// it until the application stops, then the query reads it back for the request.
    /// </summary>
    private static async Task<Created<TeamFolderPullRequestView>> Open(Opening opening, TeamFolderCaller who, TeamFolderEdit edit,
        string? forge, string? repository, string? baseBranch, CancellationToken cancellation)
    {
        // The domain refuses an absent repository or branch with the text "null".
        var change = new TeamFolderChangeId(edit, RepositoryBranch.Of(Forge.Named(forge ?? GitHub), repository!, baseBranch!));
        await opening.Open.HandleAsync(new OpenTeamFolderPullRequestCommand(who.TeamSpace, change, who.Author), cancellation);
        var opened = await opening.Retrieve.HandleAsync(new RetrieveOpenedTeamFolderPullRequestQuery(who.TeamSpace, change), opening.Aborted);
        return TypedResults.Created(opened.Address, TeamFolderPullRequestView.Of(opened));
    }

    /// <summary>The command that opens a team folder pull request, the query that reads it back, and the request's abort.</summary>
    private sealed record Opening(OpenTeamFolderPullRequestUseCase Open, RetrieveOpenedTeamFolderPullRequestUseCase Retrieve, CancellationToken Aborted);

    /// <summary>Who changes the team folder: the caller's team space, the caller as the author of the change, the language they read.</summary>
    private sealed record TeamFolderCaller(TeamSpaceId TeamSpace, Reviewer Author, Language Language)
    {
        public static TeamFolderCaller Of(HttpContext context, CallerTeamSpace caller) =>
            new(caller.Of(context), CallerName.Of(context), RequestLanguage.Of(context.Request));
    }
}
