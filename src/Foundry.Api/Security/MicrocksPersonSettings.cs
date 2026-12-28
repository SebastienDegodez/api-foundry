using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Settings;

namespace Foundry.Api.Security;

/// <summary>
/// How Foundry gets the token a person reads Microcks with (PRD-access A1.5), off unless <c>FOUNDRY_MICROCKS_PERSON_TOKEN</c> says so, since the
/// identity provider must be prepared: <c>same-realm</c> exchanges the token of their session (RFC 8693) for one of the client
/// <c>FOUNDRY_MICROCKS_PERSON_AUDIENCE</c> (<c>microcks-app</c> by default); <c>separate-realms</c> exchanges it for an assertion for the issuer that
/// setting then names, which Microcks' realm turns into a token of its own (RFC 7523).
/// </summary>
internal sealed record MicrocksPersonSettings(string Audience, bool HasItsOwnRealm)
{
    private const string Setting = "foundry.microcks.person-token";
    private const string AudienceSetting = "foundry.microcks.person-audience";

    /// <summary>The client that stands for Microcks in the realm it ships with.</summary>
    private const string StandardClient = "microcks-app";

    /// <summary>The settings of the instance; none when they are off, or when Microcks is read without any token.</summary>
    public static MicrocksPersonSettings? Of(IConfiguration configuration)
    {
        var audience = Text(configuration, AudienceSetting);
        MicrocksPersonSettings? settings = Text(configuration, Setting) switch
        {
            null => null,
            "same-realm" => new(audience ?? StandardClient, HasItsOwnRealm: false),
            "separate-realms" => new(audience ?? throw Missing(AudienceSetting, "the issuer of Microcks' realm is missing"), HasItsOwnRealm: true),
            _ => throw Missing(Setting, "same-realm or separate-realms is expected"),
        };
        return settings is not null && MicrocksPersonModule.IsReadWithAToken(configuration) ? settings : null;
    }

    private static string? Text(IConfiguration configuration, string name) =>
        FoundrySettings.Text(configuration, name)?.Trim() is { Length: > 0 } text ? text : null;

    private static ArgumentException Missing(string name, string expected) => new($"{FoundrySettings.EnvironmentName(name)}: {expected}", nameof(name));
}
