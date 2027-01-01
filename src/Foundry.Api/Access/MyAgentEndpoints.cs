using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.Api.Access;

/// <summary>
/// « Connecter un agent » (A6.5). <c>GET /api/my-agents/waiting</c>: the agents that wait for the person signed in to the web page, and the team spaces they may
/// connect them for. <c>POST /api/my-agents/connections</c>, body <c>{ "client": "claude-code", "space": "payments-team", "mayPropose": false }</c>, connects one with
/// this and nothing else; <c>POST /api/my-agents/refusals</c>, body <c>{ "client": "claude-code" }</c>, refuses it; both answer 204. <c>GET /api/my-agents/sign-in?request=</c>: where
/// the browser goes next, at the identity provider, for the gateway to receive the token of the person. <c>GET /api/agent-presence</c> is for the front of API Foundry
/// MCP (<see cref="McpAgents"/>). « Mes agents » (A6.10). <c>GET /api/my-agents</c>: those of the person; <c>GET /api/admin/agents</c>: all of them, for an administrator of the
/// instance. <c>PATCH /api/agents/{id}</c>, body <c>{ "mayPropose": false }</c>, changes what one may do, for its person; <c>DELETE</c> of the same path disconnects it, for
/// its person or an administrator of the instance; both answer 204; <c>PUT /api/agents/{id}/administration</c>, body
/// <c>{ "charge": "api", "api": "cart-api", "days": 7 }</c>, gives it something to administer (A6.8), <c>DELETE</c> takes it back; <c>GET /api/agents/{id}/calls</c>, for the same people, what it did (A6.11). No cache keeps any answer.
/// </summary>
internal static class MyAgentEndpoints
{
    /// <summary>The most characters of a request of sign-in, which carries the addresses and the state of the agent.</summary>
    private const int LongestSignIn = 8_000;

    /// <summary>What a request of sign-in must hold to come back to the gateway.</summary>
    private static readonly string[] Required = ["client_id", "redirect_uri", "state"];

    /// <summary>All it may hold (OAuth 2.1, OpenID Connect, RFC 8707).</summary>
    private static readonly HashSet<string> Forwarded =
        new([.. Required, "response_type", "scope", "code_challenge", "code_challenge_method", "nonce", "resource", "audience"], StringComparer.Ordinal);

    public static RouteGroupBuilder MapMyAgents(this RouteGroupBuilder api)
    {
        api.MapGet("/agent-presence", McpAgents.PresentAsync).AllowAnonymous();
        var mine = Unkept(api.MapGroup("/my-agents"));
        mine.MapGet("", async (Paging paging, ListMyAgentsUseCase list, CancellationToken cancellationToken) =>
            ConnectedAgentsPageView.Of(await list.HandleAsync(cancellationToken), paging));
        mine.MapGet("/waiting", async (ListWaitingAgentsUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        mine.MapPost("/connections", async (AgentConnectionBody? body, ConnectAgentUseCase connect, IHostApplicationLifetime lifetime) =>
        {
            await connect.HandleAsync(
                new ConnectAgentCommand(NewId(), ClientOf(body?.Client), AccessRequests.SpaceOf(body?.Space ?? string.Empty), body?.MayPropose ?? false)
                {
                    Administration = body?.Administration?.Read(),
                }, lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        mine.MapPost("/refusals", async (AgentRefusalBody? body, RefuseAgentUseCase refuse, IHostApplicationLifetime lifetime) =>
        {
            await refuse.HandleAsync(new RefuseAgentCommand(NewId(), ClientOf(body?.Client)), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        mine.MapGet("/sign-in", SignInAsync).WithMetadata(new LongText("request", LongestSignIn));
        Unkept(api.MapAdministration()).MapGet("/agents", async (Paging paging, ListInstanceAgentsUseCase list, CancellationToken cancellationToken) =>
            ConnectedAgentsPageView.Of(await list.HandleAsync(cancellationToken), paging));
        MapConnected(Unkept(api.MapGroup("/agents/{id}")));
        return api;
    }

    private static void MapConnected(RouteGroupBuilder agent)
    {
        agent.MapGet("/calls", async (string id, Paging paging, ReadAgentHistoryUseCase read, CancellationToken cancellationToken) =>
            AgentHistoryPageView.Of(await read.HandleAsync(new ReadAgentHistoryQuery(AgentOf(id), AgentHistoryPageView.RowsOf(paging)), cancellationToken), paging));
        agent.MapPatch("", async (string id, AgentRightsBody? body, ChangeAgentRightsUseCase change, IHostApplicationLifetime lifetime) =>
        {
            await change.HandleAsync(
                new ChangeAgentRightsCommand(NewId(), AgentOf(id), body?.MayPropose ?? throw new MalformedRequestException("mayPropose")), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        agent.MapPut("/administration", async (string id, AgentAdministrationBody? body, GiveAgentAdministrationUseCase give, IHostApplicationLifetime lifetime) =>
        {
            await give.HandleAsync(
                new GiveAgentAdministrationCommand(NewId(), AgentOf(id), (body ?? throw new MalformedRequestException("charge")).Read()), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        agent.MapDelete("/administration", async (string id, WithdrawAgentAdministrationUseCase withdraw, IHostApplicationLifetime lifetime) =>
        {
            await withdraw.HandleAsync(new WithdrawAgentAdministrationCommand(NewId(), AgentOf(id)), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
        agent.MapDelete("", async (string id, DisconnectAgentUseCase disconnect, IHostApplicationLifetime lifetime) =>
        {
            await disconnect.HandleAsync(new DisconnectAgentCommand(NewId(), AgentOf(id)), lifetime.ApplicationStopping);
            return TypedResults.NoContent();
        });
    }

    private static RouteGroupBuilder Unkept(RouteGroupBuilder routes) => routes.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });

    /// <summary>
    /// The address of the provider, with what the gateway asked it: <c>request</c>, the query it sent the browser with. What Foundry does not know is refused, never
    /// dropped: a protection the gateway counts on (PKCE) would be lost unseen. The browser goes on for the client of API Foundry MCP alone
    /// (<see cref="McpAgents.PersonClientSetting"/>): the page would otherwise lend its name to the sign-in of any other. The provider checks where it sends the browser back.
    /// </summary>
    private static async Task<AgentSignInView> SignInAsync(HttpContext context, string? request, IConfiguration configuration, IOptionsMonitor<JwtBearerOptions> bearer)
    {
        var asked = QueryHelpers.ParseQuery(request);
        foreach (var (name, value) in asked)
        {
            if (!Forwarded.Contains(name) || value.Count != 1)
            {
                throw new MalformedRequestException("request");
            }
        }

        var message = new OpenIdConnectMessage { ResponseType = OpenIdConnectResponseType.Code, Scope = OpenIdConnectScope.OpenId };
        foreach (var (name, value) in asked)
        {
            message.SetParameter(name, value.ToString());
        }

        if (Required.Any(name => string.IsNullOrEmpty(message.GetParameter(name))) || message.ResponseType != OpenIdConnectResponseType.Code
            || message.ClientId != FoundrySettings.Text(configuration, McpAgents.PersonClientSetting))
        {
            throw new MalformedRequestException("request");
        }

        var provider = bearer.Get(JwtBearerDefaults.AuthenticationScheme).ConfigurationManager ?? throw new IdentityProviderUnavailableException();
        var known = await IdentityProviderExchange.AskAsync(() => provider.GetConfigurationAsync(context.RequestAborted), context.RequestAborted);
        message.IssuerAddress = known.AuthorizationEndpoint;
        return new AgentSignInView(message.BuildRedirectUrl());
    }

    /// <summary>What names no client waits for nobody.</summary>
    private static AgentClient ClientOf(string? client) => client is null ? throw new MalformedRequestException("client") : AgentClient.Named(client) ?? throw new AgentNotWaitingException();

    private static AgentReference AgentOf(string id) => AgentReference.Read(id) ?? throw new AgentNotFoundException();

    private static RoleDecisionId NewId() => new(Guid.NewGuid());
}

/// <summary>The body of a connection: the client of the agent, the team space, whether it may also propose, and what it administers when it is given something.</summary>
internal sealed record AgentConnectionBody(string? Client, string? Space, bool? MayPropose, AgentAdministrationBody? Administration);

/// <summary>What an agent is given to administer (A6.8): <c>api</c>, with its name, or <c>roles</c>, and for how many days, a week when none are given.</summary>
internal sealed record AgentAdministrationBody(string? Charge, string? Api, int? Days)
{
    /// <summary>What the body gives; one that names both an API and the roles, or neither, is refused.</summary>
    public AdministrationGiven Read() => new((Charge, Api) switch
    {
        ("api", { Length: > 0 } api) => AgentCharge.On(new ApiName(api)),
        ("roles", null) => AgentCharge.Roles,
        ("api" or "roles", _) => throw new MalformedRequestException("api"),
        _ => throw new MalformedRequestException("charge"),
    }, Days ?? AgentAdministration.UsualDays);
}

/// <summary>The body of a refusal: the client of the agent.</summary>
internal sealed record AgentRefusalBody(string? Client);

/// <summary>The body of a change of what an agent may do: whether it may also propose.</summary>
internal sealed record AgentRightsBody(bool? MayPropose);

/// <summary>Where the browser goes next, at the identity provider.</summary>
internal sealed record AgentSignInView(string Address);
