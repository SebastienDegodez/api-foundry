using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;

namespace Foundry.Api.TeamSpace;

/// <summary>
/// Zones 4 and 5 of the Context screen: the memory of the caller's team space (E4.2, <c>/api/team-memory</c>), the values
/// of its traffic proposed to its dictionaries (E4.7, <c>/api/dictionary-proposals</c>), each list with the discard for good
/// of one of its values, and its skills and agents without their instructions (E4.1, <c>GET /api/skills</c>). A body that
/// names no proposed value, an absent one included, is not found (404). Promoting a value is a team folder change
/// (<see cref="TeamFolderEndpoints"/>): it leaves only as a pull request.
/// </summary>
internal static class TeamMemoryEndpoints
{
    public static RouteGroupBuilder MapTeamMemory(this RouteGroupBuilder api)
    {
        api.MapGet("/team-memory", (HttpContext context, CallerTeamSpace caller, RetrieveTeamMemoryUseCase memory, CancellationToken cancellation) =>
            memory.HandleAsync(new RetrieveTeamMemoryQuery(caller.Of(context)), cancellation));
        api.MapPost("/team-memory/discard", async (FieldValueInput? input, HttpContext context, CallerTeamSpace caller, DiscardLearnedValueUseCase discard, RetrieveTeamMemoryUseCase memory, IHostApplicationLifetime lifetime) =>
        {
            var teamSpace = caller.Of(context);
            MalformedRequestException.RequireGiven(("field", input?.Field), ("value", input?.Value));
            await discard.HandleAsync(new DiscardLearnedValueCommand(teamSpace, input!.Field!, input.Value!, Author(context)), lifetime.ApplicationStopping);
            return await memory.HandleAsync(new RetrieveTeamMemoryQuery(teamSpace), context.RequestAborted);
        });
        api.MapGet("/dictionary-proposals", async (HttpContext context, CallerTeamSpace caller, ListDictionaryProposalsUseCase proposals, CancellationToken cancellation) =>
            await proposals.ListAsync(caller.Of(context), cancellation));
        api.MapPost("/dictionary-proposals/discard", async (FieldValueInput? input, HttpContext context, CallerTeamSpace caller, ListDictionaryProposalsUseCase proposals, DiscardTeamValueUseCase discard, IHostApplicationLifetime lifetime) =>
        {
            var teamSpace = caller.Of(context);
            MalformedRequestException.RequireGiven(("field", input?.Field), ("value", input?.Value));
            var proposed = await proposals.ProposedAsync(teamSpace, input!.Field, input.Value, context.RequestAborted);
            await discard.HandleAsync(new DiscardTeamValueCommand(teamSpace, proposed.Field, proposed.Value, Author(context)), lifetime.ApplicationStopping);
            return await proposals.ListAsync(teamSpace, context.RequestAborted);
        });
        api.MapGet("/skills", (HttpContext context, CallerTeamSpace caller, ListTeamSkillsUseCase skills, CancellationToken cancellation) =>
            skills.ListAsync(caller.Of(context), cancellation));
        return api;
    }

    private static string Author(HttpContext context) => CallerName.Of(context).Name;
}
