using System.Collections.Concurrent;
using System.Diagnostics;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Foundry.Api.Security;

/// <summary>
/// The identity providers of the partner companies this replica knows (FR-603, Q5): seeded by the settings or declared by an
/// administrator, on this replica or on another one, never needing a restart. Each company has a scheme that checks the
/// bearer tokens of its issuer and, when the browser session is on, one that signs its people in; both are added the first
/// time the company is read. An issuer or a company this replica does not know is looked for again in what the platform
/// keeps, an unknown issuer once a second at most, so that a flood of tokens never becomes a flood of reads.
/// </summary>
internal sealed partial class PartnerProviders(
    IPartnerCompaniesGateway companies, IAuthenticationSchemeProvider schemes, IConfiguration configuration, ILogger<PartnerProviders> log,
    BrowserSessionSettings? session = null) : IDisposable
{
    private const string BearerPrefix = "Partner:";
    private const string SignInPrefix = "PartnerSignIn:";
    private static readonly TimeSpan BetweenReads = TimeSpan.FromSeconds(1);

    /// <summary>The issuer of the instance, which is never a partner's: its tokens look for nothing.</summary>
    private readonly PartnerIssuer? internalIssuer = PartnerIssuer.Read(configuration["FOUNDRY_OIDC_AUTH_SERVER_URL"]);

    private readonly ConcurrentDictionary<PartnerCompanyId, PartnerProvider> providers = new();
    private readonly SemaphoreSlim reading = new(1, 1);
    private volatile PartnerCompanies? known;
    private Exception? unread;
    private long lastRead;

    /// <summary>
    /// The partner companies known here, for the rights of an identity: never guessed. While they could not be read once, an
    /// identity is neither a partner's nor an internal one, and the request fails as the read did.
    /// </summary>
    public PartnerCompanies Known => known ?? throw (unread ?? new InvalidOperationException("The partner companies are not read yet"));

    /// <summary>The scheme that checks the bearer tokens of this issuer; none for an issuer of no partner known here.</summary>
    public string? BearerSchemeOf(PartnerIssuer issuer) => known?.FederatedBy(issuer) is { } partner ? BearerPrefix + partner.Declared.Id.Value : null;

    /// <summary>The scheme that signs the people of this company in.</summary>
    public static string SignInSchemeOf(PartnerCompanyId company) => SignInPrefix + company.Value;

    /// <summary>The provider whose bearer tokens this scheme checks; none for another scheme.</summary>
    public PartnerProvider? OfBearerScheme(string? scheme) => OfScheme(scheme, BearerPrefix);

    /// <summary>The provider this scheme signs in at; none for another scheme.</summary>
    public PartnerProvider? OfSignInScheme(string? scheme) => OfScheme(scheme, SignInPrefix);

    /// <summary>Reads the partner companies when they were never read.</summary>
    public async Task EnsureReadAsync(CancellationToken cancellationToken)
    {
        if (known is null)
        {
            await ReadUnlessAsync(() => known is not null, cancellationToken);
        }
    }

    /// <summary>Looks for the company of this issuer when it is not known here; an issuer of no partner is asked once a second at most.</summary>
    public async Task LookForAsync(PartnerIssuer issuer, CancellationToken cancellationToken)
    {
        if (issuer != internalIssuer && BearerSchemeOf(issuer) is null)
        {
            await ReadUnlessAsync(() => BearerSchemeOf(issuer) is not null || (lastRead != 0 && Stopwatch.GetElapsedTime(lastRead) < BetweenReads), cancellationToken);
        }
    }

    /// <summary>The provider of the company this address names, looked for again when it is not known here; none for a company that does not exist.</summary>
    public async Task<PartnerProvider?> FindAsync(string? company, CancellationToken cancellationToken)
    {
        if (!PartnerCompanyId.IsPartnerCompany(company))
        {
            return null;
        }

        var named = new PartnerCompanyId(company!);
        if (known?.Find(named) is null)
        {
            await ReadUnlessAsync(() => known?.Find(named) is not null, cancellationToken);
        }

        return providers.GetValueOrDefault(named);
    }

    /// <summary>Reads the partner companies again, a new one having been declared here.</summary>
    public Task RefreshAsync(CancellationToken cancellationToken) => ReadUnlessAsync(() => false, cancellationToken);

    public void Dispose()
    {
        reading.Dispose();
        foreach (var provider in providers.Values)
        {
            provider.Dispose();
        }
    }

    private PartnerProvider? OfScheme(string? scheme, string prefix) =>
        scheme?.StartsWith(prefix, StringComparison.Ordinal) == true ? providers.GetValueOrDefault(new PartnerCompanyId(scheme[prefix.Length..])) : null;

    /// <summary>One read at a time, not made when the one before it <paramref name="answered"/>; a read that fails keeps what is known.</summary>
    private async Task ReadUnlessAsync(Func<bool> answered, CancellationToken cancellationToken)
    {
        await reading.WaitAsync(cancellationToken);
        try
        {
            if (answered())
            {
                return;
            }

            lastRead = Stopwatch.GetTimestamp();
            var read = await companies.ReadAsync(cancellationToken);
            foreach (var partner in read)
            {
                Welcome(partner);
            }

            known = read;
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            unread = failure;
            LogUnread(log, failure);
        }
        finally
        {
            reading.Release();
        }
    }

    /// <summary>The provider of a company, then its schemes, which need it: a scheme is added once.</summary>
    private void Welcome(PartnerDeclaration partner)
    {
        var company = partner.Declared.Id;
        if (providers.ContainsKey(company))
        {
            return;
        }

        providers[company] = new PartnerProvider(
            partner.Declared, UserAuthorizationModule.PartnerChannelOf(configuration, partner), UserAuthorizationModule.IsOnTestNetwork(configuration, partner));
        schemes.TryAddScheme(new AuthenticationScheme(BearerPrefix + company.Value, null, typeof(JwtBearerHandler)));
        if (session is not null)
        {
            schemes.TryAddScheme(new AuthenticationScheme(SignInSchemeOf(company), null, typeof(OpenIdConnectHandler)));
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The partner companies could not be read: a company declared since is not known yet")]
    private static partial void LogUnread(ILogger logger, Exception failure);
}
