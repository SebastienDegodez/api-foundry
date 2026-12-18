using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;

namespace Foundry.AotCheck.AgentTokens;

// The four OpenIddict stores (#694), written by hand on a dictionary, as they would be on Foundry's state storage (files, then
// SQLite with Dapper.AOT): no EF Core. Every member a flow of the check reaches is written; the IQueryable members, which
// only an administration screen would call and which neither files nor Dapper can translate, refuse.

internal sealed class AgentApplication
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? ClientType { get; set; }
    public string? ApplicationType { get; set; }
    public string? ConsentType { get; set; }
    public string? DisplayName { get; set; }
    public ImmutableDictionary<CultureInfo, string> DisplayNames { get; set; } = ImmutableDictionary<CultureInfo, string>.Empty;
    public JsonWebKeySet? JsonWebKeySet { get; set; }
    public ImmutableArray<string> Permissions { get; set; } = [];
    public ImmutableArray<string> RedirectUris { get; set; } = [];
    public ImmutableArray<string> PostLogoutRedirectUris { get; set; } = [];
    public ImmutableArray<string> Requirements { get; set; } = [];
    public ImmutableDictionary<string, string> Settings { get; set; } = ImmutableDictionary<string, string>.Empty;
    public ImmutableDictionary<string, JsonElement> Properties { get; set; } = ImmutableDictionary<string, JsonElement>.Empty;
}

internal sealed class AgentAuthorization
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? ApplicationId { get; set; }
    public DateTimeOffset? CreationDate { get; set; }
    public ImmutableArray<string> Scopes { get; set; } = [];
    public string? Status { get; set; }
    public string? Subject { get; set; }
    public string? Type { get; set; }
    public ImmutableDictionary<string, JsonElement> Properties { get; set; } = ImmutableDictionary<string, JsonElement>.Empty;
}

internal sealed class AgentToken
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? ApplicationId { get; set; }
    public string? AuthorizationId { get; set; }
    public DateTimeOffset? CreationDate { get; set; }
    public DateTimeOffset? ExpirationDate { get; set; }
    public DateTimeOffset? RedemptionDate { get; set; }
    public string? Payload { get; set; }
    public string? ReferenceId { get; set; }
    public string? Status { get; set; }
    public string? Subject { get; set; }
    public string? Type { get; set; }
    public ImmutableDictionary<string, JsonElement> Properties { get; set; } = ImmutableDictionary<string, JsonElement>.Empty;
}

internal sealed class AgentScope
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? Name { get; set; }
    public string? Description { get; set; }
    public ImmutableDictionary<CultureInfo, string> Descriptions { get; set; } = ImmutableDictionary<CultureInfo, string>.Empty;
    public string? DisplayName { get; set; }
    public ImmutableDictionary<CultureInfo, string> DisplayNames { get; set; } = ImmutableDictionary<CultureInfo, string>.Empty;
    public ImmutableArray<string> Resources { get; set; } = [];
    public ImmutableDictionary<string, JsonElement> Properties { get; set; } = ImmutableDictionary<string, JsonElement>.Empty;
}

/// <summary>What a store cannot do without LINQ providers: an administration screen would get a dedicated query instead.</summary>
internal static class Unsupported
{
    public static NotSupportedException Queryable() => new("IQueryable queries are not supported by Foundry's state storage");
}

/// <summary>
/// Applications: the clients registered in Foundry's configuration, plus the MCP clients that name themselves by a Client ID
/// Metadata Document (an https URL as client_id), resolved on the fly by <see cref="ClientIdMetadataDocuments"/>.
/// </summary>
internal sealed class AgentApplicationStore(ClientIdMetadataDocuments documents) : IOpenIddictApplicationStore<AgentApplication>
{
    private readonly ConcurrentDictionary<string, AgentApplication> applications = new(StringComparer.Ordinal);

    public ValueTask<long> CountAsync(CancellationToken cancellationToken) => new(applications.Count);
    public ValueTask<long> CountAsync<TResult>(Func<IQueryable<AgentApplication>, IQueryable<TResult>> query, CancellationToken cancellationToken) => throw Unsupported.Queryable();

    public ValueTask CreateAsync(AgentApplication application, CancellationToken cancellationToken)
    {
        applications[application.Id] = application;
        return default;
    }

    public ValueTask DeleteAsync(AgentApplication application, CancellationToken cancellationToken)
    {
        applications.TryRemove(application.Id, out _);
        return default;
    }

    public ValueTask<AgentApplication?> FindByIdAsync(string identifier, CancellationToken cancellationToken) =>
        applications.TryGetValue(identifier, out var application) ? new(application) : FindByClientIdAsync(identifier, cancellationToken);

    public async ValueTask<AgentApplication?> FindByClientIdAsync(string identifier, CancellationToken cancellationToken)
    {
        var registered = applications.Values.FirstOrDefault(a => a.ClientId == identifier);
        if (registered is not null || !ClientIdMetadataDocuments.IsMetadataDocumentUrl(identifier))
        {
            return registered;
        }

        // A CIMD client is never stored: its document is the registration, fetched again when the cache forgets it. Its id is
        // its client_id, so the authorizations and tokens find it again by FindByIdAsync.
        return await documents.ResolveAsync(identifier, cancellationToken);
    }

    public IAsyncEnumerable<AgentApplication> FindByPostLogoutRedirectUriAsync(string uri, CancellationToken cancellationToken) =>
        applications.Values.Where(a => a.PostLogoutRedirectUris.Contains(uri)).ToAsyncEnumerable();

    public IAsyncEnumerable<AgentApplication> FindByRedirectUriAsync(string uri, CancellationToken cancellationToken) =>
        applications.Values.Where(a => a.RedirectUris.Contains(uri)).ToAsyncEnumerable();

    public ValueTask<TResult?> GetAsync<TState, TResult>(Func<IQueryable<AgentApplication>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();
    public ValueTask<string?> GetApplicationTypeAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.ApplicationType);
    public ValueTask<string?> GetClientIdAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.ClientId);
    public ValueTask<string?> GetClientSecretAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.ClientSecret);
    public ValueTask<string?> GetClientTypeAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.ClientType);
    public ValueTask<string?> GetConsentTypeAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.ConsentType);
    public ValueTask<string?> GetDisplayNameAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.DisplayName);
    public ValueTask<ImmutableDictionary<CultureInfo, string>> GetDisplayNamesAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.DisplayNames);
    public ValueTask<string?> GetIdAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.Id);
    public ValueTask<JsonWebKeySet?> GetJsonWebKeySetAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.JsonWebKeySet);
    public ValueTask<ImmutableArray<string>> GetPermissionsAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.Permissions);
    public ValueTask<ImmutableArray<string>> GetPostLogoutRedirectUrisAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.PostLogoutRedirectUris);
    public ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.Properties);
    public ValueTask<ImmutableArray<string>> GetRedirectUrisAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.RedirectUris);
    public ValueTask<ImmutableArray<string>> GetRequirementsAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.Requirements);
    public ValueTask<ImmutableDictionary<string, string>> GetSettingsAsync(AgentApplication application, CancellationToken cancellationToken) => new(application.Settings);
    public ValueTask<AgentApplication> InstantiateAsync(CancellationToken cancellationToken) => new(new AgentApplication());

    public IAsyncEnumerable<AgentApplication> ListAsync(int? count, int? offset, CancellationToken cancellationToken) =>
        applications.Values.Skip(offset ?? 0).Take(count ?? int.MaxValue).ToAsyncEnumerable();

    public IAsyncEnumerable<TResult> ListAsync<TState, TResult>(Func<IQueryable<AgentApplication>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();

    public ValueTask SetApplicationTypeAsync(AgentApplication application, string? type, CancellationToken cancellationToken) => Set(() => application.ApplicationType = type);
    public ValueTask SetClientIdAsync(AgentApplication application, string? identifier, CancellationToken cancellationToken) => Set(() => application.ClientId = identifier);
    public ValueTask SetClientSecretAsync(AgentApplication application, string? secret, CancellationToken cancellationToken) => Set(() => application.ClientSecret = secret);
    public ValueTask SetClientTypeAsync(AgentApplication application, string? type, CancellationToken cancellationToken) => Set(() => application.ClientType = type);
    public ValueTask SetConsentTypeAsync(AgentApplication application, string? type, CancellationToken cancellationToken) => Set(() => application.ConsentType = type);
    public ValueTask SetDisplayNameAsync(AgentApplication application, string? name, CancellationToken cancellationToken) => Set(() => application.DisplayName = name);
    public ValueTask SetDisplayNamesAsync(AgentApplication application, ImmutableDictionary<CultureInfo, string> names, CancellationToken cancellationToken) => Set(() => application.DisplayNames = names);
    public ValueTask SetJsonWebKeySetAsync(AgentApplication application, JsonWebKeySet? set, CancellationToken cancellationToken) => Set(() => application.JsonWebKeySet = set);
    public ValueTask SetPermissionsAsync(AgentApplication application, ImmutableArray<string> permissions, CancellationToken cancellationToken) => Set(() => application.Permissions = permissions);
    public ValueTask SetPostLogoutRedirectUrisAsync(AgentApplication application, ImmutableArray<string> uris, CancellationToken cancellationToken) => Set(() => application.PostLogoutRedirectUris = uris);
    public ValueTask SetPropertiesAsync(AgentApplication application, ImmutableDictionary<string, JsonElement> properties, CancellationToken cancellationToken) => Set(() => application.Properties = properties);
    public ValueTask SetRedirectUrisAsync(AgentApplication application, ImmutableArray<string> uris, CancellationToken cancellationToken) => Set(() => application.RedirectUris = uris);
    public ValueTask SetRequirementsAsync(AgentApplication application, ImmutableArray<string> requirements, CancellationToken cancellationToken) => Set(() => application.Requirements = requirements);
    public ValueTask SetSettingsAsync(AgentApplication application, ImmutableDictionary<string, string> settings, CancellationToken cancellationToken) => Set(() => application.Settings = settings);

    public ValueTask UpdateAsync(AgentApplication application, CancellationToken cancellationToken) => CreateAsync(application, cancellationToken);

    private static ValueTask Set(Action set)
    {
        set();
        return default;
    }
}

/// <summary>Authorizations: one per agent a person connected (« Agents connectés », A6.10); revoking it revokes its tokens.</summary>
internal sealed class AgentAuthorizationStore : IOpenIddictAuthorizationStore<AgentAuthorization>
{
    private readonly ConcurrentDictionary<string, AgentAuthorization> authorizations = new(StringComparer.Ordinal);

    public IEnumerable<AgentAuthorization> All => authorizations.Values;

    public ValueTask<long> CountAsync(CancellationToken cancellationToken) => new(authorizations.Count);
    public ValueTask<long> CountAsync<TResult>(Func<IQueryable<AgentAuthorization>, IQueryable<TResult>> query, CancellationToken cancellationToken) => throw Unsupported.Queryable();

    public ValueTask CreateAsync(AgentAuthorization authorization, CancellationToken cancellationToken)
    {
        authorizations[authorization.Id] = authorization;
        return default;
    }

    public ValueTask DeleteAsync(AgentAuthorization authorization, CancellationToken cancellationToken)
    {
        authorizations.TryRemove(authorization.Id, out _);
        return default;
    }

    public IAsyncEnumerable<AgentAuthorization> FindAsync(string? subject, string? client, string? status, string? type, ImmutableArray<string>? scopes, CancellationToken cancellationToken) =>
        authorizations.Values.Where(a => Matches(a, subject, client, status, type) && (scopes is null || scopes.Value.All(a.Scopes.Contains))).ToAsyncEnumerable();

    public IAsyncEnumerable<AgentAuthorization> FindByApplicationIdAsync(string identifier, CancellationToken cancellationToken) =>
        authorizations.Values.Where(a => a.ApplicationId == identifier).ToAsyncEnumerable();

    public ValueTask<AgentAuthorization?> FindByIdAsync(string identifier, CancellationToken cancellationToken) =>
        new(authorizations.GetValueOrDefault(identifier));

    public IAsyncEnumerable<AgentAuthorization> FindBySubjectAsync(string subject, CancellationToken cancellationToken) =>
        authorizations.Values.Where(a => a.Subject == subject).ToAsyncEnumerable();

    public ValueTask<string?> GetApplicationIdAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.ApplicationId);
    public ValueTask<TResult?> GetAsync<TState, TResult>(Func<IQueryable<AgentAuthorization>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();
    public ValueTask<DateTimeOffset?> GetCreationDateAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.CreationDate);
    public ValueTask<string?> GetIdAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.Id);
    public ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.Properties);
    public ValueTask<ImmutableArray<string>> GetScopesAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.Scopes);
    public ValueTask<string?> GetStatusAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.Status);
    public ValueTask<string?> GetSubjectAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.Subject);
    public ValueTask<string?> GetTypeAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => new(authorization.Type);
    public ValueTask<AgentAuthorization> InstantiateAsync(CancellationToken cancellationToken) => new(new AgentAuthorization());

    public IAsyncEnumerable<AgentAuthorization> ListAsync(int? count, int? offset, CancellationToken cancellationToken) =>
        authorizations.Values.Skip(offset ?? 0).Take(count ?? int.MaxValue).ToAsyncEnumerable();

    public IAsyncEnumerable<TResult> ListAsync<TState, TResult>(Func<IQueryable<AgentAuthorization>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();

    public ValueTask<long> PruneAsync(DateTimeOffset threshold, CancellationToken cancellationToken)
    {
        // The rule of OpenIddict's own stores: an ad hoc or revoked authorization created before the threshold goes.
        var pruned = authorizations.Values
            .Where(a => a.CreationDate < threshold && (a.Status != OpenIddictConstants.Statuses.Valid || a.Type == OpenIddictConstants.AuthorizationTypes.AdHoc))
            .Count(a => authorizations.TryRemove(a.Id, out _));
        return new(pruned);
    }

    public ValueTask<long> RevokeAsync(string? subject, string? client, string? status, string? type, CancellationToken cancellationToken) =>
        Revoke(a => Matches(a, subject, client, status, type));

    public ValueTask<long> RevokeByApplicationIdAsync(string identifier, CancellationToken cancellationToken) => Revoke(a => a.ApplicationId == identifier);
    public ValueTask<long> RevokeBySubjectAsync(string subject, CancellationToken cancellationToken) => Revoke(a => a.Subject == subject);

    public ValueTask SetApplicationIdAsync(AgentAuthorization authorization, string? identifier, CancellationToken cancellationToken) => Set(() => authorization.ApplicationId = identifier);
    public ValueTask SetCreationDateAsync(AgentAuthorization authorization, DateTimeOffset? date, CancellationToken cancellationToken) => Set(() => authorization.CreationDate = date);
    public ValueTask SetPropertiesAsync(AgentAuthorization authorization, ImmutableDictionary<string, JsonElement> properties, CancellationToken cancellationToken) => Set(() => authorization.Properties = properties);
    public ValueTask SetScopesAsync(AgentAuthorization authorization, ImmutableArray<string> scopes, CancellationToken cancellationToken) => Set(() => authorization.Scopes = scopes);
    public ValueTask SetStatusAsync(AgentAuthorization authorization, string? status, CancellationToken cancellationToken) => Set(() => authorization.Status = status);
    public ValueTask SetSubjectAsync(AgentAuthorization authorization, string? subject, CancellationToken cancellationToken) => Set(() => authorization.Subject = subject);
    public ValueTask SetTypeAsync(AgentAuthorization authorization, string? type, CancellationToken cancellationToken) => Set(() => authorization.Type = type);
    public ValueTask UpdateAsync(AgentAuthorization authorization, CancellationToken cancellationToken) => CreateAsync(authorization, cancellationToken);

    private static bool Matches(AgentAuthorization a, string? subject, string? client, string? status, string? type) =>
        (subject is null || a.Subject == subject) && (client is null || a.ApplicationId == client)
        && (status is null || a.Status == status) && (type is null || a.Type == type);

    private ValueTask<long> Revoke(Func<AgentAuthorization, bool> which)
    {
        long revoked = 0;
        foreach (var authorization in authorizations.Values.Where(which))
        {
            authorization.Status = OpenIddictConstants.Statuses.Revoked;
            revoked++;
        }

        return new(revoked);
    }

    private static ValueTask Set(Action set)
    {
        set();
        return default;
    }
}

/// <summary>Tokens: authorization codes and refresh tokens (redeemed once, then rotated); access tokens are JWTs, not stored.</summary>
internal sealed class AgentTokenStore : IOpenIddictTokenStore<AgentToken>
{
    private readonly ConcurrentDictionary<string, AgentToken> tokens = new(StringComparer.Ordinal);

    public IEnumerable<AgentToken> All => tokens.Values;

    public ValueTask<long> CountAsync(CancellationToken cancellationToken) => new(tokens.Count);
    public ValueTask<long> CountAsync<TResult>(Func<IQueryable<AgentToken>, IQueryable<TResult>> query, CancellationToken cancellationToken) => throw Unsupported.Queryable();

    public ValueTask CreateAsync(AgentToken token, CancellationToken cancellationToken)
    {
        tokens[token.Id] = token;
        return default;
    }

    public ValueTask DeleteAsync(AgentToken token, CancellationToken cancellationToken)
    {
        tokens.TryRemove(token.Id, out _);
        return default;
    }

    public IAsyncEnumerable<AgentToken> FindAsync(string? subject, string? client, string? status, string? type, CancellationToken cancellationToken) =>
        tokens.Values.Where(t => Matches(t, subject, client, status, type)).ToAsyncEnumerable();

    public IAsyncEnumerable<AgentToken> FindByApplicationIdAsync(string identifier, CancellationToken cancellationToken) =>
        tokens.Values.Where(t => t.ApplicationId == identifier).ToAsyncEnumerable();

    public IAsyncEnumerable<AgentToken> FindByAuthorizationIdAsync(string identifier, CancellationToken cancellationToken) =>
        tokens.Values.Where(t => t.AuthorizationId == identifier).ToAsyncEnumerable();

    public ValueTask<AgentToken?> FindByIdAsync(string identifier, CancellationToken cancellationToken) => new(tokens.GetValueOrDefault(identifier));

    public ValueTask<AgentToken?> FindByReferenceIdAsync(string identifier, CancellationToken cancellationToken) =>
        new(tokens.Values.FirstOrDefault(t => t.ReferenceId == identifier));

    public IAsyncEnumerable<AgentToken> FindBySubjectAsync(string subject, CancellationToken cancellationToken) =>
        tokens.Values.Where(t => t.Subject == subject).ToAsyncEnumerable();

    public ValueTask<string?> GetApplicationIdAsync(AgentToken token, CancellationToken cancellationToken) => new(token.ApplicationId);
    public ValueTask<TResult?> GetAsync<TState, TResult>(Func<IQueryable<AgentToken>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();
    public ValueTask<string?> GetAuthorizationIdAsync(AgentToken token, CancellationToken cancellationToken) => new(token.AuthorizationId);
    public ValueTask<DateTimeOffset?> GetCreationDateAsync(AgentToken token, CancellationToken cancellationToken) => new(token.CreationDate);
    public ValueTask<DateTimeOffset?> GetExpirationDateAsync(AgentToken token, CancellationToken cancellationToken) => new(token.ExpirationDate);
    public ValueTask<string?> GetIdAsync(AgentToken token, CancellationToken cancellationToken) => new(token.Id);
    public ValueTask<string?> GetPayloadAsync(AgentToken token, CancellationToken cancellationToken) => new(token.Payload);
    public ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(AgentToken token, CancellationToken cancellationToken) => new(token.Properties);
    public ValueTask<DateTimeOffset?> GetRedemptionDateAsync(AgentToken token, CancellationToken cancellationToken) => new(token.RedemptionDate);
    public ValueTask<string?> GetReferenceIdAsync(AgentToken token, CancellationToken cancellationToken) => new(token.ReferenceId);
    public ValueTask<string?> GetStatusAsync(AgentToken token, CancellationToken cancellationToken) => new(token.Status);
    public ValueTask<string?> GetSubjectAsync(AgentToken token, CancellationToken cancellationToken) => new(token.Subject);
    public ValueTask<string?> GetTypeAsync(AgentToken token, CancellationToken cancellationToken) => new(token.Type);
    public ValueTask<AgentToken> InstantiateAsync(CancellationToken cancellationToken) => new(new AgentToken());

    public IAsyncEnumerable<AgentToken> ListAsync(int? count, int? offset, CancellationToken cancellationToken) =>
        tokens.Values.Skip(offset ?? 0).Take(count ?? int.MaxValue).ToAsyncEnumerable();

    public IAsyncEnumerable<TResult> ListAsync<TState, TResult>(Func<IQueryable<AgentToken>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();

    public ValueTask<long> PruneAsync(DateTimeOffset threshold, CancellationToken cancellationToken)
    {
        var pruned = tokens.Values
            .Where(t => t.CreationDate < threshold && (t.Status is not (OpenIddictConstants.Statuses.Inactive or OpenIddictConstants.Statuses.Valid) || t.ExpirationDate < DateTimeOffset.UtcNow))
            .Count(t => tokens.TryRemove(t.Id, out _));
        return new(pruned);
    }

    public ValueTask<long> RevokeAsync(string? subject, string? client, string? status, string? type, CancellationToken cancellationToken) =>
        Revoke(t => Matches(t, subject, client, status, type));

    public ValueTask<long> RevokeByApplicationIdAsync(string identifier, CancellationToken cancellationToken = default) => Revoke(t => t.ApplicationId == identifier);
    public ValueTask<long> RevokeByAuthorizationIdAsync(string identifier, CancellationToken cancellationToken = default) => Revoke(t => t.AuthorizationId == identifier);
    public ValueTask<long> RevokeBySubjectAsync(string subject, CancellationToken cancellationToken = default) => Revoke(t => t.Subject == subject);

    public ValueTask SetApplicationIdAsync(AgentToken token, string? identifier, CancellationToken cancellationToken) => Set(() => token.ApplicationId = identifier);
    public ValueTask SetAuthorizationIdAsync(AgentToken token, string? identifier, CancellationToken cancellationToken) => Set(() => token.AuthorizationId = identifier);
    public ValueTask SetCreationDateAsync(AgentToken token, DateTimeOffset? date, CancellationToken cancellationToken) => Set(() => token.CreationDate = date);
    public ValueTask SetExpirationDateAsync(AgentToken token, DateTimeOffset? date, CancellationToken cancellationToken) => Set(() => token.ExpirationDate = date);
    public ValueTask SetPayloadAsync(AgentToken token, string? payload, CancellationToken cancellationToken) => Set(() => token.Payload = payload);
    public ValueTask SetPropertiesAsync(AgentToken token, ImmutableDictionary<string, JsonElement> properties, CancellationToken cancellationToken) => Set(() => token.Properties = properties);
    public ValueTask SetRedemptionDateAsync(AgentToken token, DateTimeOffset? date, CancellationToken cancellationToken) => Set(() => token.RedemptionDate = date);
    public ValueTask SetReferenceIdAsync(AgentToken token, string? identifier, CancellationToken cancellationToken) => Set(() => token.ReferenceId = identifier);
    public ValueTask SetStatusAsync(AgentToken token, string? status, CancellationToken cancellationToken) => Set(() => token.Status = status);
    public ValueTask SetSubjectAsync(AgentToken token, string? subject, CancellationToken cancellationToken) => Set(() => token.Subject = subject);
    public ValueTask SetTypeAsync(AgentToken token, string? type, CancellationToken cancellationToken) => Set(() => token.Type = type);
    public ValueTask UpdateAsync(AgentToken token, CancellationToken cancellationToken) => CreateAsync(token, cancellationToken);

    private static bool Matches(AgentToken t, string? subject, string? client, string? status, string? type) =>
        (subject is null || t.Subject == subject) && (client is null || t.ApplicationId == client)
        && (status is null || t.Status == status) && (type is null || t.Type == type);

    private ValueTask<long> Revoke(Func<AgentToken, bool> which)
    {
        long revoked = 0;
        foreach (var token in tokens.Values.Where(which))
        {
            token.Status = OpenIddictConstants.Statuses.Revoked;
            revoked++;
        }

        return new(revoked);
    }

    private static ValueTask Set(Action set)
    {
        set();
        return default;
    }
}

/// <summary>Scopes: fixed by Foundry's configuration (RegisterScopes), so this store finds none and refuses to keep any.</summary>
internal sealed class AgentScopeStore : IOpenIddictScopeStore<AgentScope>
{
    public ValueTask<long> CountAsync(CancellationToken cancellationToken) => new(0L);
    public ValueTask<long> CountAsync<TResult>(Func<IQueryable<AgentScope>, IQueryable<TResult>> query, CancellationToken cancellationToken) => throw Unsupported.Queryable();
    public ValueTask CreateAsync(AgentScope scope, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask DeleteAsync(AgentScope scope, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask<AgentScope?> FindByIdAsync(string identifier, CancellationToken cancellationToken) => new((AgentScope?)null);
    public ValueTask<AgentScope?> FindByNameAsync(string name, CancellationToken cancellationToken) => new((AgentScope?)null);
    public IAsyncEnumerable<AgentScope> FindByNamesAsync(ImmutableArray<string> names, CancellationToken cancellationToken) => AsyncEnumerable.Empty<AgentScope>();
    public IAsyncEnumerable<AgentScope> FindByResourceAsync(string resource, CancellationToken cancellationToken) => AsyncEnumerable.Empty<AgentScope>();
    public ValueTask<TResult?> GetAsync<TState, TResult>(Func<IQueryable<AgentScope>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();
    public ValueTask<string?> GetDescriptionAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.Description);
    public ValueTask<ImmutableDictionary<CultureInfo, string>> GetDescriptionsAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.Descriptions);
    public ValueTask<string?> GetDisplayNameAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.DisplayName);
    public ValueTask<ImmutableDictionary<CultureInfo, string>> GetDisplayNamesAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.DisplayNames);
    public ValueTask<string?> GetIdAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.Id);
    public ValueTask<string?> GetNameAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.Name);
    public ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.Properties);
    public ValueTask<ImmutableArray<string>> GetResourcesAsync(AgentScope scope, CancellationToken cancellationToken) => new(scope.Resources);
    public ValueTask<AgentScope> InstantiateAsync(CancellationToken cancellationToken) => new(new AgentScope());
    public IAsyncEnumerable<AgentScope> ListAsync(int? count, int? offset, CancellationToken cancellationToken) => AsyncEnumerable.Empty<AgentScope>();
    public IAsyncEnumerable<TResult> ListAsync<TState, TResult>(Func<IQueryable<AgentScope>, TState, IQueryable<TResult>> query, TState state, CancellationToken cancellationToken) => throw Unsupported.Queryable();
    public ValueTask SetDescriptionAsync(AgentScope scope, string? description, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask SetDescriptionsAsync(AgentScope scope, ImmutableDictionary<CultureInfo, string> descriptions, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask SetDisplayNameAsync(AgentScope scope, string? name, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask SetDisplayNamesAsync(AgentScope scope, ImmutableDictionary<CultureInfo, string> names, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask SetNameAsync(AgentScope scope, string? name, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask SetPropertiesAsync(AgentScope scope, ImmutableDictionary<string, JsonElement> properties, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask SetResourcesAsync(AgentScope scope, ImmutableArray<string> resources, CancellationToken cancellationToken) => throw Fixed();
    public ValueTask UpdateAsync(AgentScope scope, CancellationToken cancellationToken) => throw Fixed();

    private static NotSupportedException Fixed() => new("Foundry's scopes are fixed by its configuration");
}
