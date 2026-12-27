using System.Security.Claims;
using Foundry.Domain.Access;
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
/// The identity of a pipeline, that of an SDK repository or one trusted with the contract of an API (EP-007, Q3): the OIDC token its forge signs for one run of a workflow, sent as
/// it is, without any secret kept in the repository nor a token of Foundry. Its scheme checks the signature by the keys the
/// issuer publishes (RS256 alone; <see cref="IssuerKeys"/>, which reads them again for a key not known yet), the issuer, the audience,
/// the public address of Foundry, and its time; keys that cannot be read are a temporary failure
/// (<see cref="IdentityProviderUnavailableException"/>), never an acceptance. It keeps of the token the repository, its name, the reference
/// and the event, which the use cases decide on (<c>SdkContractReaders</c>, <c>ReadPipelineContractUseCase</c>). The token of a pipeline of Azure DevOps has its own scheme
/// (<see cref="AzureDevOpsPipelineHandler"/>). No default scheme leads to either: only the routes
/// of <see cref="Policy"/> look at such a token, every other one answers 401.
/// </summary>
internal static class SdkPipelines
{
    /// <summary>The policy of the contracts a pipeline reads: a pipeline, or an internal person.</summary>
    public const string Policy = "SdkContract";

    /// <summary>The scheme that checks the token of a workflow; the type of the identities it gives.</summary>
    internal const string Scheme = "SdkPipeline";

    internal const string RepositoryClaim = "repository_id";
    internal const string RepositoryNameClaim = "repository";
    internal const string ReferenceClaim = "ref";
    internal const string EventClaim = "event_name";

    private const string ReaderScheme = "SdkContractReader";

    /// <summary>How long Foundry waits for the keys of the issuer, its two answers together, and the most it reads of one.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private const long LargestAnswer = 1024 * 1024;

    public static AuthenticationBuilder AddSdkPipelines(this AuthenticationBuilder authentication, IConfiguration configuration)
    {
        var workflows = ForgesModule.SdkPipelineTokensOf(configuration);
        if (workflows is { } signed)
        {
            authentication.AddJwtBearer(Scheme, _ => { });
            authentication.Services.AddOptions<JwtBearerOptions>(Scheme).Configure<TimeProvider>((options, clock) => Check(options, signed.Issuer, signed.Audience, clock));
        }

        var organisations = ForgesModule.AzureDevOpsPipelinesIssuerOf(configuration) + "/";
        authentication.AddScheme<AuthenticationSchemeOptions, AzureDevOpsPipelineHandler>(AzureDevOpsPipelineHandler.Name, _ => { });
        authentication.Services.AddSingleton<AzureDevOpsPipelineKeys>();
        authentication.AddPolicyScheme(ReaderScheme, ReaderScheme, options => options.ForwardDefaultSelector = context =>
            FoundrySecurity.BearerOf(context.Request)?.Issuer is { } named && SchemeOf(named, workflows?.Issuer, organisations) is { } scheme
                ? scheme
                : context.RequestServices.GetRequiredService<IOptions<AuthenticationOptions>>().Value is var internals ? internals.DefaultAuthenticateScheme ?? internals.DefaultScheme : null);
        authentication.Services.AddAuthorizationBuilder().AddPolicy(Policy, policy =>
            policy.AddAuthenticationSchemes(ReaderScheme).RequireAuthenticatedUser().AddRequirements(new InternalUserRequirement()));
        return authentication;
    }

    /// <summary>The scheme of the forge whose pipelines have this issuer, read in a token not checked yet; none for any other issuer.</summary>
    private static string? SchemeOf(string issuer, string? workflows, string organisations)
    {
        if (issuer == workflows)
        {
            return Scheme;
        }

        return issuer.StartsWith(organisations, StringComparison.Ordinal) ? AzureDevOpsPipelineHandler.Name : null;
    }

    /// <summary>The run of a CI this principal is, on either forge, the claims of the identity its scheme gave, one missing read as empty; none for a person.</summary>
    public static PipelineRun? RunOf(ClaimsPrincipal caller) =>
        caller.Identities.FirstOrDefault(identity => identity.AuthenticationType == Scheme) is { } run
            ? new PipelineRun(ValueOf(run, RepositoryClaim), new PipelineTrigger(ValueOf(run, ReferenceClaim), ValueOf(run, EventClaim)))
            : AzureDevOpsPipelineHandler.RunOf(caller);

    /// <summary>The same run as the trusted pipelines know it, with the name its repository had when it started; none for a person, nor for a pipeline of Azure DevOps, which nobody can trust with a contract by itself.</summary>
    public static WorkflowRun? WorkflowOf(ClaimsPrincipal caller) =>
        caller.Identities.FirstOrDefault(identity => identity.AuthenticationType == Scheme) is { } run
            ? new WorkflowRun(new WorkflowRepository(ValueOf(run, RepositoryClaim), ValueOf(run, RepositoryNameClaim)), new WorkflowStart(ValueOf(run, ReferenceClaim), ValueOf(run, EventClaim)))
            : null;

    private static string ValueOf(ClaimsIdentity run, string claim) => run.FindFirst(claim)?.Value ?? string.Empty;

    private static void Check(JwtBearerOptions options, string issuer, string audience, TimeProvider clock)
    {
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.Backchannel = new HttpClient { Timeout = Patience, MaxResponseContentBufferSize = LargestAnswer };
        options.ConfigurationManager = new IssuerKeys(ReaderOf(issuer, options.Backchannel), clock);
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
                var kept = context.Principal!.Claims.Where(claim => claim.Type is RepositoryClaim or RepositoryNameClaim or ReferenceClaim or EventClaim);
                context.Principal = new ClaimsPrincipal(new ClaimsIdentity(kept, Scheme));
                return Task.CompletedTask;
            },
        };
    }

    /// <summary>Reads what this issuer publishes, its keys included; an answer that names another issuer is a failure.</summary>
    private static Func<Task<OpenIdConnectConfiguration>> ReaderOf(string issuer, HttpClient channel)
    {
        var documents = new HttpDocumentRetriever(channel) { RequireHttps = !issuer.StartsWith("http:", StringComparison.Ordinal) };
        return async () =>
        {
            using var patience = new CancellationTokenSource(Patience);
            var published = await OpenIdConnectConfigurationRetriever.GetAsync(issuer + "/.well-known/openid-configuration", documents, patience.Token);
            return published.Issuer == issuer ? published : throw new InvalidOperationException("The issuer " + issuer + " names another one");
        };
    }

    /// <summary>The keys are known before the scheme checks the signature; keys that cannot be read are no refusal of the token.</summary>
    private static async Task RequireKeysAsync(MessageReceivedContext context)
    {
        try
        {
            await ((IssuerKeys)context.Options.ConfigurationManager!).KnowingAsync(
                FoundrySecurity.BearerOf(context.Request)?.Kid is { Length: > 0 } key ? key : null, context.HttpContext.RequestAborted);
        }
        catch (InvalidOperationException unread)
        {
            throw new IdentityProviderUnavailableException(unread);
        }
    }
}
