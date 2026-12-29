using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.Api.Access;

/// <summary>
/// « Connecter un agent » (A6.5). <c>GET /api/my-agents/waiting</c>: the agents that wait for the person signed in to the web page, and the team spaces they may
/// connect them for. <c>POST /api/my-agents/connections</c>, body <c>{ "client": "claude-code", "space": "payments-team", "mayPropose": false }</c>, connects one with
/// this and nothing else; <c>POST /api/my-agents/refusals</c>, body <c>{ "client": "claude-code" }</c>, refuses it; both answer 204. <c>GET /api/my-agents/sign-in</c>: where
/// the browser goes next, at the identity provider, for the gateway to receive the token of the person. <c>GET /api/agent-presence</c> is for the front of API Foundry
/// MCP (<see cref="McpAgents"/>). No cache keeps any answer.
/// </summary>
internal static class MyAgentEndpoints
{
    public static RouteGroupBuilder MapMyAgents(this RouteGroupBuilder api)
    {
        api.MapGet("/agent-presence", McpAgents.PresentAsync).AllowAnonymous();
        var mine = api.MapGroup("/my-agents").AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        mine.MapGet("/waiting", async (ListWaitingAgentsUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        mine.MapPost("/connections", async (AgentConnectionBody? body, ConnectAgentUseCase connect, IHostApplicationLifetime lifetime) =>
        {
            await connect.HandleAsync(
                new ConnectAgentCommand(NewId(), ClientOf(body?.Client), AccessRequests.SpaceOf(body?.Space ?? string.Empty), body?.MayPropose ?? false), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        mine.MapPost("/refusals", async (AgentRefusalBody? body, RefuseAgentUseCase refuse, IHostApplicationLifetime lifetime) =>
        {
            await refuse.HandleAsync(new RefuseAgentCommand(NewId(), ClientOf(body?.Client)), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        mine.MapGet("/sign-in", SignInAsync);
        return api;
    }

    /// <summary>
    /// The address of the provider, with what the gateway asked it and nothing more. Foundry opens nothing by it: the provider checks the client and where it sends
    /// the browser back, as if the gateway had named it itself.
    /// </summary>
    private static async Task<AgentSignInView> SignInAsync(HttpContext context, IOptionsMonitor<JwtBearerOptions> bearer)
    {
        var asked = context.Request.Query;
        var request = new OpenIdConnectMessage
        {
            ClientId = Given(asked, "clientId"),
            RedirectUri = Given(asked, "redirectUri"),
            State = Given(asked, "state"),
            ResponseType = OpenIdConnectResponseType.Code,
            Scope = OpenIdConnectScope.OpenId,
        };
        var provider = bearer.Get(JwtBearerDefaults.AuthenticationScheme).ConfigurationManager ?? throw new IdentityProviderUnavailableException();
        var known = await IdentityProviderExchange.AskAsync(() => provider.GetConfigurationAsync(context.RequestAborted), context.RequestAborted);
        request.IssuerAddress = known.AuthorizationEndpoint;
        return new AgentSignInView(request.BuildRedirectUrl());
    }

    private static string Given(IQueryCollection asked, string name) =>
        asked[name].ToString() is { Length: > 0 } value ? value : throw new MalformedRequestException(name);

    /// <summary>What names no client waits for nobody.</summary>
    private static AgentClient ClientOf(string? client) => client is null ? throw new MalformedRequestException("client") : AgentClient.Named(client) ?? throw new AgentNotWaitingException();

    private static RoleDecisionId NewId() => new(Guid.NewGuid());
}

/// <summary>The body of a connection: the client of the agent, the team space, and whether it may also propose.</summary>
internal sealed record AgentConnectionBody(string? Client, string? Space, bool? MayPropose);

/// <summary>The body of a refusal: the client of the agent.</summary>
internal sealed record AgentRefusalBody(string? Client);

/// <summary>Where the browser goes next, at the identity provider.</summary>
internal sealed record AgentSignInView(string Address);
