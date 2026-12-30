using System.Collections.Concurrent;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;

namespace Foundry.Api.Security;

/// <summary>
/// The identity providers of the partner companies this replica knows (FR-603, Q5): seeded by the settings or declared by an
/// administrator, on this replica or on another one, never needing a restart. Each company has a scheme that checks the
/// bearer tokens of its issuer and, when the browser session is on, one that signs its people in; both are added the first
/// time the company is read, and gone with it: a company that left the list, or is declared by another issuer, is never
/// reached at its former provider. An issuer or a company this replica does not know is looked for again in what the platform
/// keeps, once a second at most (<see cref="PacedReading"/>), so that a flood of tokens or of names never becomes a flood of
/// reads; a list a minute old is read again before it answers for a partner, so that a company changed or withdrawn on another
/// replica has, within the minute, neither the sessions nor the tokens it had.
/// </summary>
internal sealed partial class PartnerProviders : IDisposable
{
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(1);

    private readonly IPartnerCompaniesGateway companies;
    private readonly PartnerSchemes schemes;
    private readonly IConfiguration configuration;
    private readonly TimeProvider clock;
    private readonly ILogger<PartnerProviders> log;

    /// <summary>The issuer of the instance, which is never a partner's: its tokens look for nothing.</summary>
    private readonly PartnerIssuer? internalIssuer;

    private readonly ConcurrentDictionary<PartnerCompanyId, PartnerProvider> providers = new();
    private readonly PacedReading reading;
    private volatile PartnerCompanies? known;
    private volatile Exception? unread;

    private bool sharedMeasureTold;

    /// <summary>When the companies known here were read.</summary>
    private long knownAt;

    public PartnerProviders(IPartnerCompaniesGateway companies, PartnerSchemes schemes, IConfiguration configuration, TimeProvider clock, ILogger<PartnerProviders> log)
    {
        this.companies = companies;
        this.schemes = schemes;
        this.configuration = configuration;
        this.clock = clock;
        this.log = log;
        internalIssuer = PartnerIssuer.Read(configuration["FOUNDRY_OIDC_AUTH_SERVER_URL"]);
        reading = new PacedReading(ReadAsync, clock);
    }

    /// <summary>
    /// The partner companies known here, for the rights of an identity: never guessed. While they could not be read once, an
    /// identity is neither a partner's nor an internal one, and the request fails (503).
    /// </summary>
    public PartnerCompanies Known => known ?? throw new PartnerCompaniesUnavailableException(unread);

    /// <summary>The scheme that checks the bearer tokens of this issuer; none for an issuer of no partner known here.</summary>
    public string? BearerSchemeOf(PartnerIssuer issuer) => known?.FederatedBy(issuer) is { } partner ? PartnerSchemes.BearerOf(partner.Declared.Id) : null;

    /// <summary>The provider of the company of this slug, in its present partnership; none for a company that is not known here, or no more, or by another issuer.</summary>
    public PartnerProvider? Of(string? slug) =>
        known?.WithSlugOf(slug)?.Declared is { } company
        && providers.GetValueOrDefault(company.Id) is { } provider && company.Issuer == provider.Company.Issuer ? provider : null;

    /// <summary>
    /// The provider the schemes of this company are set by, for their options alone: there from before its schemes are added
    /// until after they are removed, whatever the list says meanwhile.
    /// </summary>
    public PartnerProvider? Behind(PartnerCompanyId? schemesOf) => schemesOf is null ? null : providers.GetValueOrDefault(schemesOf);

    /// <summary>
    /// Reads the partner companies when they were never read. The requests that wait for that first reading are not bounded: the
    /// tokens of the instance are among them, and a replica that starts under load refuses none.
    /// </summary>
    public async Task EnsureReadAsync(CancellationToken cancellationToken)
    {
        if (known is null)
        {
            var asked = clock.GetTimestamp();
            await reading.UntilAsync(() => known is not null || reading.AnsweredSince(asked), cancellationToken);
        }
    }

    /// <summary>
    /// Looks for the company of this issuer when it is not known here, an issuer of no partner being asked once a second at most.
    /// It never waits for the reading of another request, which would hold back the tokens of the instance that name it otherwise;
    /// a token of a partner does, when the list is a minute old.
    /// </summary>
    public async Task LookForAsync(PartnerIssuer issuer, CancellationToken cancellationToken)
    {
        if (issuer == internalIssuer)
        {
            return;
        }

        await EnsureReadAsync(cancellationToken);
        if (Known.FederatedBy(issuer) is null)
        {
            await reading.UnlessRecentAsync(cancellationToken);
        }
        else
        {
            await RequireFreshAsync(reading.UntilAsync, cancellationToken);
        }
    }

    /// <summary>
    /// The provider of the company of this slug, none for a company that does not exist. One that is not known here is looked for
    /// in a list read after it was asked: the names asked within a second of the last reading wait for the next one, which
    /// answers them all, a hundred names at once at most, the first reading included. A list that cannot be read tells nothing:
    /// the request fails (503), as it does for the names past a hundred.
    /// </summary>
    public async Task<PartnerProvider?> FindAsync(string? company, CancellationToken cancellationToken) =>
        PartnerCompanyId.IsPartnerCompany(company) ? await FindAsync(company!, reading.UntilUnlessCrowdedAsync, cancellationToken) : null;

    /// <summary>The provider of the company a session is of, as <see cref="FindAsync(string?, CancellationToken)"/>: Foundry gave that session, so however many wait, none is refused.</summary>
    public Task<PartnerProvider?> OfSessionAsync(PartnerCompanyId company, CancellationToken cancellationToken) =>
        FindAsync(company.Value, reading.UntilAsync, cancellationToken);

    /// <summary>Reads the partner companies again, a new one having been declared here.</summary>
    public Task RefreshAsync(CancellationToken cancellationToken) => reading.NowAsync(cancellationToken);

    public void Dispose()
    {
        reading.Dispose();
        foreach (var provider in providers.Values)
        {
            provider.Dispose();
        }
    }

    /// <summary>How a request waits for the next reading: among a hundred at most, or however many they are.</summary>
    private delegate Task Waiting(Func<bool> isAnswered, CancellationToken cancellationToken);

    private async Task<PartnerProvider?> FindAsync(string company, Waiting wait, CancellationToken cancellationToken)
    {
        var asked = clock.GetTimestamp();
        if (known is not null)
        {
            await RequireFreshAsync(wait, cancellationToken);
        }

        if (Of(company) is { } provider)
        {
            return provider;
        }

        await wait(() => Of(company) is not null || reading.AnsweredSince(asked), cancellationToken);
        // The failure first: a reading that succeeds in between forgets it once the companies are known, never before.
        var failure = unread;
        return Of(company) ?? (failure is null ? null : throw new PartnerCompaniesUnavailableException(failure));
    }

    /// <summary>
    /// Has the partner companies, read once already, read again when they were read a minute ago or more, those who ask
    /// meanwhile waiting for that one reading: a company changed or withdrawn on another replica is never answered
    /// for on a list older than that. One that cannot be read fails the request (503), which ends no session.
    /// </summary>
    private async Task RequireFreshAsync(Waiting wait, CancellationToken cancellationToken)
    {
        var asked = clock.GetTimestamp();
        await wait(() => IsFresh() || reading.AnsweredSince(asked), cancellationToken);
        if (!IsFresh())
        {
            throw new PartnerCompaniesUnavailableException(unread);
        }
    }

    private bool IsFresh() => clock.GetElapsedTime(Volatile.Read(ref knownAt)) < Fresh;

    /// <summary>Reads the partner companies and adds or removes their schemes; a read that fails keeps what is known, one its caller left tells nothing.</summary>
    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var began = clock.GetTimestamp();
            var read = await companies.ReadAsync(cancellationToken);
            foreach (var partner in read)
            {
                Welcome(partner, read.BeginningOf(partner.Declared.Id));
            }

            Volatile.Write(ref knownAt, began);
            known = read;
            unread = null;
            TellSharedMeasure(read);
            foreach (var company in providers.Keys.Where(company => read.Find(company) is null))
            {
                LeaveOut(company);
            }
        }
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
        {
            unread = failure;
            LogUnread(log, failure);
        }
    }

    /// <summary>
    /// Says once that behind a proxy nobody declared, every client shares the measure of the addresses that name a company
    /// (<see cref="PortalAddressLimit"/>): when the companies are read, for one may be declared long after the start.
    /// </summary>
    private void TellSharedMeasure(PartnerCompanies read)
    {
        // The name ASP.NET Core reads ASPNETCORE_FORWARDEDHEADERS_ENABLED by.
        var trusted = string.Equals(configuration["ForwardedHeaders_Enabled"], "true", StringComparison.OrdinalIgnoreCase);
        if (!trusted && read.Any() && !Interlocked.Exchange(ref sharedMeasureTold, true))
        {
            LogSharedMeasure(log);
        }
    }

    /// <summary>The provider of a company, then its schemes, which need it: added once for one issuer, anew for another, or for the same one put back.</summary>
    private void Welcome(PartnerDeclaration partner, DateTimeOffset? since)
    {
        var company = partner.Declared.Id;
        if (providers.GetValueOrDefault(company) is { } provider)
        {
            if (provider.Company.Issuer == partner.Declared.Issuer && provider.Since == since)
            {
                return;
            }

            LeaveOut(company);
        }

        providers[company] = new PartnerProvider(
            partner.Declared, UserAuthorizationModule.PartnerChannelOf(configuration), UserAuthorizationModule.AllowsTestNetwork(configuration))
        {
            Since = since,
        };
        schemes.Add(company);
    }

    /// <summary>Forgets a company, its schemes first, then its provider and the channel to it.</summary>
    private void LeaveOut(PartnerCompanyId company)
    {
        schemes.Remove(company);
        if (providers.TryRemove(company, out var provider))
        {
            provider.Dispose();
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Partner companies sign in here, and ASPNETCORE_FORWARDEDHEADERS_ENABLED (ingress.trustForwardedHeaders of the chart) is not true: behind a proxy, every client is that proxy, and a single one that asks too often keeps every partner from signing in")]
    private static partial void LogSharedMeasure(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The partner companies could not be read: a company declared since is not known yet")]
    private static partial void LogUnread(ILogger logger, Exception failure);
}
