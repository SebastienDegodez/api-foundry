using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Traffic;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Settings;

namespace Foundry.Api.Traffic;

/// <summary>
/// The traffic of the caller's team space (E2.1, E2.3, E2.4, E2.7): its traffic listener and the Collector configuration
/// that reaches it (<c>GET /api/traffic</c>, zones 3 and 4 of the Sources screen), the exchanges it keeps
/// (<c>GET /api/traffic/exchanges</c>), each flow bound to its contract (<c>GET /api/traffic/bindings</c>), and the
/// candidate examples they give each API (<c>GET /api/traffic/candidates</c>), opened as a proposal to review
/// (<c>POST /api/traffic/candidates</c>). Translates the request into the use cases' inputs; the rules live in Traffic
/// observation and Test design.
/// </summary>
internal static class TrafficEndpoints
{
    public static RouteGroupBuilder MapTraffic(this RouteGroupBuilder api, IConfiguration configuration)
    {
        // The OTLP address a team's Collector exports to, as the Sources screen shows it: Foundry's own for this deployment.
        var endpoint = FoundrySettings.Text(configuration, "foundry.otlp.endpoint") ?? "https://foundry.example.com:4318";
        var traffic = api.MapGroup("/traffic");
        traffic.MapGet("", async (HttpContext context, CallerTeamSpace caller, SummarizeTrafficReceptionUseCase summarize, CancellationToken cancellation) =>
            TrafficView.Of(await summarize.SummarizeAsync(caller.Of(context), cancellation), endpoint));
        traffic.MapGet("/exchanges", async (HttpContext context, CallerTeamSpace caller, ListObservedExchangesUseCase exchanges, CancellationToken cancellation) =>
            await exchanges.ListAsync(caller.Of(context), cancellation));
        traffic.MapGet("/bindings", async (HttpContext context, CallerTeamSpace caller, BindTrafficFlowsUseCase bind, CancellationToken cancellation) =>
            await bind.BindAsync(caller.Of(context), cancellation));
        traffic.MapGet("/candidates", async (HttpContext context, CallerTeamSpace caller, ListTrafficCandidatesUseCase candidates, CancellationToken cancellation) =>
        {
            var teamSpace = caller.Of(context);
            return TrafficCandidatesView.Of(await candidates.ListAsync(teamSpace, cancellation), teamSpace);
        });
        traffic.MapPost("/candidates", async (CandidatesRequest? request, HttpContext context, CallerTeamSpace caller, ProposeTrafficExamplesUseCase propose,
            SubmitProposalUseCase submit, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var api = request is { ApiName: { } name, ApiVersion: { } version }
                ? ApiIdentity.Of(name, version)
                : throw new MalformedRequestException("apiName and apiVersion are required");
            var asking = ProposalCaller.Of(context, caller);
            var id = Guid.NewGuid().ToString();
            var draft = await propose.HandleAsync(new ProposeTrafficExamplesQuery(id, asking.TeamSpace, api), lifetime.ApplicationStopping);
            await submit.HandleAsync(draft.Submission, lifetime.ApplicationStopping);
            return TypedResults.Created("/api/proposals/" + id, await ProposalEndpoints.Review(retrieve, new ProposalId(id), asking, context.RequestAborted));
        });
        return api;
    }
}

/// <summary>The API whose candidates a person opens: its name and version.</summary>
internal sealed record CandidatesRequest(string? ApiName, string? ApiVersion);
