namespace Foundry.Domain.Catalogue;

/// <summary>A means to prove to an agent who one is, by the name the card gives it.</summary>
public sealed record AgentScheme
{
    private static readonly (string Field, AgentSchemeKind Kind)[] Kinds =
    [
        ("apiKeySecurityScheme", AgentSchemeKind.ApiKey),
        ("httpAuthSecurityScheme", AgentSchemeKind.Http),
        ("oauth2SecurityScheme", AgentSchemeKind.OAuth2),
        ("openIdConnectSecurityScheme", AgentSchemeKind.OpenIdConnect),
        ("mtlsSecurityScheme", AgentSchemeKind.MutualTls),
    ];

    private readonly CardField scheme;

    internal AgentScheme(string name, CardField scheme)
    {
        Name = name;
        this.scheme = scheme;
    }

    public string Name { get; }

    public AgentSchemeKind Kind => Kinds.FirstOrDefault(known => scheme.Field(known.Field).IsObject()).Kind;

    /// <summary>What a caller needs to use it: the field that carries the key and where it goes, the HTTP scheme, or the address of the provider; empty when the card does not say.</summary>
    public string Detail => Kind switch
    {
        AgentSchemeKind.ApiKey => Said("apiKeySecurityScheme", "name") + " (" + Said("apiKeySecurityScheme", "location") + ")",
        AgentSchemeKind.Http => Said("httpAuthSecurityScheme", "scheme"),
        AgentSchemeKind.OAuth2 => Said("oauth2SecurityScheme", "oauth2MetadataUrl"),
        AgentSchemeKind.OpenIdConnect => Said("openIdConnectSecurityScheme", "openIdConnectUrl"),
        _ => string.Empty,
    };

    private string Said(string kind, string field) => scheme.Field(kind).Field(field).Text();
}

/// <summary>The kinds of means of authentication the A2A format knows; <see cref="Unknown"/> for any other.</summary>
public enum AgentSchemeKind
{
    Unknown,
    ApiKey,
    Http,
    OAuth2,
    OpenIdConnect,
    MutualTls,
}
