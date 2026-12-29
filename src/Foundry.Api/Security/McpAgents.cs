using Foundry.Api.Catalogue;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Security;
using Foundry.Toolkit.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Foundry.Api.Security;

/// <summary>
/// The agents that call through API Foundry MCP (A6.5). The gateway calls with the token of the person, which does not say which agent asked it:
/// the front asks Foundry first (<see cref="PresentAsync"/>) and adds the answer, <see cref="Header"/>, to the call. An agent that writes this header itself
/// is overwritten by the front; whoever calls Foundry directly with it only takes rights away from themselves: what an agent administers (A6.8) counts
/// only with the token the gateway obtained. A call that bears it
/// is served as that agent, within what its person ticked and nothing else (<see cref="BoundAsync"/>).
/// </summary>
internal static class McpAgents
{
    /// <summary>The header by which the front of API Foundry MCP tells the agent of a call.</summary>
    public const string Header = "X-Foundry-Agent";

    /// <summary>
    /// The setting that names the client API Foundry MCP obtains the person's token with: a call made with a token of this client that names no agent is
    /// refused, so that a front that forgets to ask opens nothing.
    /// </summary>
    public const string PersonClientSetting = "foundry.mcp.person-client";

    /// <summary>The scheme that checks the token of an agent: issued by the provider of the instance, for the address of API Foundry MCP.</summary>
    private const string Scheme = "FoundryMcpAgent";

    public static AuthenticationBuilder AddMcpAgents(this AuthenticationBuilder authentication, IConfiguration configuration, string? issuer) =>
        authentication.AddJwtBearer(Scheme, options =>
        {
            options.Authority = issuer;
            options.RequireHttpsMetadata = issuer?.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ?? true;
            options.MapInboundClaims = false;
            // Without a published address, there is no agent: no token has this audience.
            options.TokenValidationParameters.ValidAudience = FoundrySettings.Text(configuration, AgentConnectionEndpoints.AddressSetting) ?? Scheme;
        });

    /// <summary>
    /// An instance that publishes API Foundry MCP names its client: without it, a front that names no agent would give each of them every right of its person.
    /// </summary>
    public static void RequireSettings(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, AgentConnectionEndpoints.AddressSetting) is not null && FoundrySettings.Text(configuration, PersonClientSetting) is null)
        {
            throw new ArgumentException($"{PersonClientSetting} is required with {AgentConnectionEndpoints.AddressSetting}: name the client API Foundry MCP signs people in with", nameof(configuration));
        }
    }

    /// <summary>
    /// The agent that calls the front, from its own token, and the header the front adds. A token that is not one of an agent is no refusal here: the
    /// gateway refuses it, and tells the agent where to sign in.
    /// </summary>
    public static async Task<IResult> PresentAsync(HttpContext context, PresentAgentUseCase present, IHostApplicationLifetime lifetime)
    {
        var read = await context.AuthenticateAsync(Scheme);
        if (read.Succeeded && UserAuthorizationModule.AgentNamedBy(read.Principal) is { } agent)
        {
            await present.HandleAsync(new PresentAgentCommand(new RoleDecisionId(Guid.NewGuid()), agent), lifetime.ApplicationStopping);
            context.Response.Headers[Header] = AgentReference.Of(agent).Text;
        }

        return TypedResults.NoContent();
    }

    /// <summary>Once the request is signed in, before any right is read: the call of an agent becomes that of the agent, not of its person. A page anyone
    /// reads is no exception: it shows more to a person who is signed in.</summary>
    public static async Task BoundAsync(HttpContext context, RequestDelegate next)
    {
        if (context.User.Identity?.IsAuthenticated == true && !UserAuthorizationModule.IsAgent(context.User))
        {
            if (context.Request.Headers.TryGetValue(Header, out var named))
            {
                await BoundAsync(context, named.ToString());
            }
            else if (IsOfTheGateway(context))
            {
                throw new AgentNotRecognisedException();
            }
        }

        await next(context);
    }

    /// <summary>The agent this call is served as, beside its person, however the header writes it; none for anyone else.</summary>
    public static AgentReference? NamedIn(HttpContext context) => UserAuthorizationModule.IsAgent(context.User) ? AgentReference.Read(context.Request.Headers[Header].ToString()) : null;

    private static async Task BoundAsync(HttpContext context, string named)
    {
        if (PersonalTokenHandler.IsClaimedBy(context.Request) || AgentReference.Read(named) is not { } agent || UserAuthorizationModule.PersonNamedBy(context.User) is not { } person)
        {
            throw new AgentNotRecognisedException();
        }

        var given = await context.RequestServices.GetRequiredService<IdentifyAgentUseCase>().HandleAsync(new IdentifyAgentQuery(person, agent), context.RequestAborted);
        // Another program of the person administers nothing: it does not take, by this header, what the person gave their agent.
        var rights = IsOfTheGateway(context) ? given : given with { Administration = null };
        context.User = UserAuthorizationModule.AgentOf(context.User, rights);
        var called = new PersonAgent(person, agent.Client);
        context.RequestServices.GetRequiredService<TokenUseRecorder>().NoteOnceAnswered(context, called);
        context.RequestServices.GetRequiredService<AgentCallRecorder>().NoteOnceAnswered(context, called, rights);
    }

    private static bool IsOfTheGateway(HttpContext context) =>
        FoundrySettings.Text(context.RequestServices.GetRequiredService<IConfiguration>(), PersonClientSetting) is { } client && UserAuthorizationModule.IsOfClient(context.User, client);
}
