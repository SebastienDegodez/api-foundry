using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// The scheme that checks the token Azure DevOps signs for a run of a pipeline (EP-007, principle 7). At every call, before anything of the token is
/// believed or anyone asked: the issuer it names is one Foundry makes of an organisation declared and not withdrawn
/// (<see cref="IdentifyPipelineIssuerUseCase"/>). Then its signature by the keys of that issuer (RS256 alone), its time, its audience and its subject.
/// <para>
/// Its audience is always <see cref="Audience"/>, never this instance: a token a pipeline asked for another service is worth the same here. What bounds
/// it: it was signed for the pipeline itself and not for a service connection (<see cref="Subject"/>), less than <see cref="Life"/> ago, whatever the end it names;
/// and the use cases accept it from the organisation, the repository and the pipeline Foundry reads for that API, on its default branch, for the contract of that API alone.
/// </para>
/// Its repository (<c>rpo_id</c>) is an identifier, its branch (<c>rpo_ref</c>) a text and its pipeline (<c>def_id</c>) a text or a number, or it is refused. Every refusal, whatever its reason, is the one
/// of a pipeline that is not the one of the repository: the caller reads none of what was wrong, which the
/// log tells. Keys that cannot be read are a temporary failure (<see cref="IdentityProviderUnavailableException"/>), never an acceptance.
/// </summary>
internal sealed class AzureDevOpsPipelineHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logs, UrlEncoder encoder, IdentifyPipelineIssuerUseCase identify, AzureDevOpsPipelineKeys keys, IEnumerable<IExceptionHandler> refusals)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logs, encoder)
{
    /// <summary>The name of the scheme; the type of the identities it gives.</summary>
    public const string Name = "AzureDevOpsPipeline";

    /// <summary>The audience Azure DevOps writes in every such token.</summary>
    public const string Audience = "api://AzureADTokenExchange";

    internal const string RepositoryClaim = "rpo_id";
    internal const string ReferenceClaim = "rpo_ref";
    internal const string PipelineClaim = "def_id";

    /// <summary>The organisation whose keys signed the token, as an administrator declared it: never one the token names by itself.</summary>
    private const string SignedBy = "signed_by";

    /// <summary>What the subject of a token of a pipeline begins with; the one of a service connection begins with <c>sc://</c>.</summary>
    private const string Subject = "p://";

    /// <summary>How long after its signature a token is taken: it is asked for just before it is used.</summary>
    private static readonly TimeSpan Life = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan Skew = TimeSpan.FromMinutes(1);

    /// <summary>The run whose token gave this identity; none for the identity of another scheme.</summary>
    public static PipelineRun? RunOf(ClaimsPrincipal caller) =>
        caller.Identities.FirstOrDefault(identity => identity.AuthenticationType == Name) is { } run
            ? new PipelineRun(SdkRepositoryIdentity.In(run.FindFirst(SignedBy)!.Value, run.FindFirst(RepositoryClaim)!.Value),
                PipelineTrigger.OfPipeline(run.FindFirst(ReferenceClaim)!.Value, run.FindFirst(PipelineClaim)!.Value))
            : null;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (FoundrySecurity.BearerOf(Request) is not { } token)
        {
            return AuthenticateResult.NoResult();
        }

        try
        {
            var organisation = await identify.HandleAsync(new IdentifyPipelineIssuerQuery(token.Issuer), Context.RequestAborted);
            var issuer = await keys.KnowingAsync(organisation, token, Context.RequestAborted);
            var read = await new JsonWebTokenHandler().ValidateTokenAsync(token.EncodedToken, RulesOf(token.Issuer, issuer));
            return read.IsValid ? Accepted(token, organisation) : AuthenticateResult.Fail(read.Exception);
        }
        catch (PipelineIssuerNotTrustedException)
        {
            return AuthenticateResult.Fail("the organisation of this pipeline is not declared in Foundry: " + Printable.Of(token.Issuer));
        }
    }

    /// <summary>Whoever is refused here reads what a pipeline that is not trusted reads, on the route asked.</summary>
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var api = new ApiName(Request.RouteValues["name"]?.ToString() ?? string.Empty);
        Exception refusal = Request.RouteValues.ContainsKey("language") ? new SdkContractReservedException(api) : new PipelineNotTrustedException(api);
        foreach (var handler in refusals)
        {
            if (await handler.TryHandleAsync(Context, refusal, Context.RequestAborted))
            {
                return;
            }
        }
    }

    private TokenValidationParameters RulesOf(string issuer, OpenIdConnectConfiguration published) => new()
    {
        ValidIssuer = issuer,
        IssuerSigningKeys = published.SigningKeys,
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        RequireSignedTokens = true,
        ValidateIssuerSigningKey = true,
        AudienceValidator = (audiences, _, _) => audiences.SequenceEqual([Audience]),
        LifetimeValidator = (from, until, token, _) => IsOfNow(from, until, (JsonWebToken)token),
    };

    /// <summary>Whether now is within the time this token names, and soon after its signature; a token that does not tell when it ends or was signed is refused.</summary>
    private bool IsOfNow(DateTime? from, DateTime? until, JsonWebToken token)
    {
        var now = TimeProvider.GetUtcNow().UtcDateTime;
        return until is { } end && now < end + Skew && !(from > now + Skew)
            && token.TryGetPayloadValue<long>(JwtRegisteredClaimNames.Iat, out _) && token.IssuedAt <= now + Skew && now < token.IssuedAt + Life + Skew;
    }

    /// <summary>
    /// The identity of a token whose signature is good: who signed it, its repository, its reference and its pipeline, and nothing else of it. They are read in the text of the
    /// token: a list of claims would tell neither a number nor an array from a text.
    /// </summary>
    private static AuthenticateResult Accepted(JsonWebToken token, ForgeOrganisationId organisation)
    {
        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(token.EncodedPayload));
        if (token.Subject?.StartsWith(Subject, StringComparison.Ordinal) != true)
        {
            return AuthenticateResult.Fail("the token is not the one of a pipeline");
        }

        return Guid.TryParseExact(TextIn(payload, RepositoryClaim), "D", out var repository) && TextIn(payload, ReferenceClaim) is { } reference && NumberIn(payload, PipelineClaim) is { } pipeline
            ? AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(SignedBy, organisation.Text), new Claim(RepositoryClaim, repository.ToString("D")), new Claim(ReferenceClaim, reference), new Claim(PipelineClaim, pipeline)], Name)), Name))
            : AuthenticateResult.Fail("the token names no repository, no branch or no pipeline: " + RepositoryClaim + ", " + ReferenceClaim + ", " + PipelineClaim);
    }

    private static string? TextIn(JsonDocument payload, string claim) =>
        payload.RootElement.TryGetProperty(claim, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>The identifier of a pipeline, a number everywhere else in the API of Azure DevOps, whether it is written as one or as a text.</summary>
    private static string? NumberIn(JsonDocument payload, string claim) =>
        payload.RootElement.TryGetProperty(claim, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetRawText() : TextIn(payload, claim);
}

/// <summary>
/// The keys of the issuers of the organisations declared (EP-007), each kept and read again as <see cref="IssuerKeys"/> says: there are never more than
/// the organisations administrators declared since Foundry started.
/// </summary>
internal sealed class AzureDevOpsPipelineKeys(IForgeKeysGateway issuers, TimeProvider clock)
{
    /// <summary>How long a reading of the keys lasts at most: two answers of the issuer.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly ConcurrentDictionary<ForgeOrganisationId, IssuerKeys> known = new();

    /// <summary>What is known of the issuer of this organisation, read again when it lacks the key this token names and a reading may start.</summary>
    /// <exception cref="IdentityProviderUnavailableException">The keys cannot be read: whether the token is good cannot be told.</exception>
    public async Task<OpenIdConnectConfiguration> KnowingAsync(ForgeOrganisationId organisation, JsonWebToken token, CancellationToken cancellationToken)
    {
        try
        {
            return await known.GetOrAdd(organisation, declared => new IssuerKeys(() => ReadAsync(declared), clock))
                .KnowingAsync(token.Kid is { Length: > 0 } key ? key : null, cancellationToken);
        }
        catch (InvalidOperationException unread)
        {
            throw new IdentityProviderUnavailableException(unread);
        }
    }

    /// <summary>Reads what the issuer publishes, within its own time: several requests wait for one reading.</summary>
    private async Task<OpenIdConnectConfiguration> ReadAsync(ForgeOrganisationId organisation)
    {
        using var patience = new CancellationTokenSource(Patience);
        var published = new OpenIdConnectConfiguration();
        foreach (var key in new JsonWebKeySet(await issuers.KeysOfAsync(organisation, patience.Token)).GetSigningKeys())
        {
            published.SigningKeys.Add(key);
        }

        return published;
    }
}
