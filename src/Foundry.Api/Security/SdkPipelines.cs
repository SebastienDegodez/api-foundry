using System.Security.Claims;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// The identity of the CI of an SDK repository (EP-007, Q3): the OIDC token its forge signs for one run of a workflow, sent as
/// it is, without any secret kept in the repository nor a token of Foundry. Its scheme checks the signature by the keys the
/// issuer publishes (RS256 alone; a key it changed is read again, the former one no longer accepted), the issuer, the audience,
/// the public address of Foundry, and its time; keys that cannot be read are a temporary failure
/// (<see cref="IdentityProviderUnavailableException"/>), never an acceptance. It keeps of the token the repository, the reference
/// and the event, which the use cases decide on (<c>SdkContractReaders</c>). No default scheme leads to it: only the two routes
/// of <see cref="Policy"/> look at such a token, every other one answers 401.
/// </summary>
internal static class SdkPipelines
{
    /// <summary>The policy of the contract an SDK is generated from: the CI of an SDK repository, or an internal person.</summary>
    public const string Policy = "SdkContract";

    /// <summary>The scheme that checks the token of a workflow; the type of the identities it gives.</summary>
    internal const string Scheme = "SdkPipeline";

    internal const string RepositoryClaim = "repository_id";
    internal const string ReferenceClaim = "ref";
    internal const string EventClaim = "event_name";

    private const string ReaderScheme = "SdkContractReader";

    /// <summary>How long Foundry waits for the keys of the issuer, and the most it reads of an answer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private const int ReadAgainAttempts = 20;
    private static readonly TimeSpan ReadAgainPause = TimeSpan.FromMilliseconds(100);

    private const long LargestAnswer = 1024 * 1024;

    public static AuthenticationBuilder AddSdkPipelines(this AuthenticationBuilder authentication, IConfiguration configuration)
    {
        var workflows = ForgesModule.SdkPipelineTokensOf(configuration);
        if (workflows is { } signed)
        {
            authentication.AddJwtBearer(Scheme, options => Check(options, signed.Issuer, signed.Audience));
        }

        authentication.AddPolicyScheme(ReaderScheme, ReaderScheme, options => options.ForwardDefaultSelector = context =>
            workflows is { } known && FoundrySecurity.BearerOf(context.Request)?.Issuer == known.Issuer
                ? Scheme
                : context.RequestServices.GetRequiredService<IOptions<AuthenticationOptions>>().Value is var internals ? internals.DefaultAuthenticateScheme ?? internals.DefaultScheme : null);
        authentication.Services.AddAuthorizationBuilder().AddPolicy(Policy, policy =>
            policy.AddAuthenticationSchemes(ReaderScheme).RequireAuthenticatedUser().AddRequirements(new InternalUserRequirement()));
        return authentication;
    }

    /// <summary>The run of a CI this principal is, the claims of the identity its scheme gave, one missing read as empty; none for a person.</summary>
    public static PipelineRun? RunOf(ClaimsPrincipal caller) =>
        caller.Identities.FirstOrDefault(identity => identity.AuthenticationType == Scheme) is { } run
            ? new PipelineRun(ValueOf(run, RepositoryClaim), new PipelineTrigger(ValueOf(run, ReferenceClaim), ValueOf(run, EventClaim)))
            : null;

    private static string ValueOf(ClaimsIdentity run, string claim) => run.FindFirst(claim)?.Value ?? string.Empty;

    private static void Check(JwtBearerOptions options, string issuer, string audience)
    {
        var plainHttp = issuer.StartsWith("http:", StringComparison.Ordinal);
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.Backchannel = new HttpClient { Timeout = Patience, MaxResponseContentBufferSize = LargestAnswer };
        options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            issuer + "/.well-known/openid-configuration",
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever(options.Backchannel) { RequireHttps = !plainHttp })
        {
            // A key the issuer withdrew signs nothing any more.
            UseLastKnownGoodConfiguration = false,
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = issuer,
            ValidAudiences = [audience, audience + "/"],
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = RequireKeysAsync,
            OnTokenValidated = context =>
            {
                var kept = context.Principal!.Claims.Where(claim => claim.Type is RepositoryClaim or ReferenceClaim or EventClaim);
                context.Principal = new ClaimsPrincipal(new ClaimsIdentity(kept, Scheme));
                return Task.CompletedTask;
            },
        };
    }

    private static async Task RequireKeysAsync(MessageReceivedContext context)
    {
        try
        {
            var keys = (ConfigurationManager<OpenIdConnectConfiguration>)context.Options.ConfigurationManager!;
            var known = await keys.GetConfigurationAsync(context.HttpContext.RequestAborted);
            if (FoundrySecurity.BearerOf(context.Request)?.Kid is { Length: > 0 } key && !Holds(known, key))
            {
                await ReadAgainAsync(keys, key, context.HttpContext.RequestAborted);
            }
        }
        catch (Exception unread) when (unread is not OperationCanceledException || !context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw new IdentityProviderUnavailableException(unread);
        }
    }

    /// <summary>
    /// Has the keys read again for a token signed by one not known yet, which the issuer may just have changed to, and waits for
    /// them a moment: they are read apart from the request, and at most once in a while (<c>RefreshInterval</c>), whatever the
    /// tokens sent. The scheme then decides, with the keys known by then.
    /// </summary>
    private static async Task ReadAgainAsync(ConfigurationManager<OpenIdConnectConfiguration> keys, string key, CancellationToken cancellationToken)
    {
        keys.RequestRefresh();
        for (var attempt = 0; attempt < ReadAgainAttempts && !Holds(await keys.GetConfigurationAsync(cancellationToken), key); attempt++)
        {
            await Task.Delay(ReadAgainPause, cancellationToken);
        }
    }

    private static bool Holds(OpenIdConnectConfiguration known, string key) => known.SigningKeys.Any(held => held.KeyId == key);
}
