using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A personal token as one JSON line (A6.3), the same in the file and in the database of the state: its identifier, its fingerprint, the
/// person (the issuer and the identifier their provider gives them), its name, its team space, its permission, its creation and its last
/// day. Never the token.
/// </summary>
internal static class PersonalTokenLines
{
    private const string Day = "yyyy-MM-dd";

    internal static string LineOf(PersonalToken token)
    {
        var ((id, fingerprint), (((issuer, subject), name), ((space, permission), (created, last)))) = (token.Key, token.Grant);
        return JsonSerializer.Serialize(
            new PersonalTokenLine(id.Text, fingerprint.Value, issuer, subject, name.Value, space.Value, PersonalTokenPermissions.TextOf(permission),
                StoreFiles.InstantText(created), last.ToString(Day, CultureInfo.InvariantCulture)),
            PersonalTokenLineJson.Default.PersonalTokenLine);
    }

    /// <summary>
    /// The token of a line. One that cannot be read is never skipped: it could be the token presented, limited in a way this version does
    /// not know.
    /// </summary>
    /// <exception cref="InvalidDataException">The line cannot be read; its message is the <paramref name="place"/> of the line.</exception>
    internal static PersonalToken TokenOf(string line, string place)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PersonalTokenLineJson.Default.PersonalTokenLine) is { } read ? TokenOf(read, place) : throw Unreadable(place, null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(place, error);
        }
    }

    private static PersonalToken TokenOf(PersonalTokenLine line, string place) =>
        line is { Fingerprint: { Length: > 0 } fingerprint, Issuer: { Length: > 0 } issuer, Subject: { Length: > 0 } subject, CreatedAt: { } created, LastDay: { } last }
        && Guid.TryParse(line.Id, out var id) && TokenName.Named(line.Name) is { } name && TeamSpaceId.IsTeamSpace(line.Space) && PersonalTokenPermissions.Read(line.Permission) is { } permission
            ? new PersonalToken(
                new TokenKey(new PersonalTokenId(id), new TokenFingerprint(fingerprint)),
                new TokenGrant(new TokenLabel(new PersonId(issuer, subject), name),
                    new TokenTerms(new TokenScope(new TeamSpaceId(line.Space!), permission), new TokenValidity(StoreFiles.Instant(created), DateOnly.ParseExact(last, Day, CultureInfo.InvariantCulture)))))
            : throw Unreadable(place, null);

    private static InvalidDataException Unreadable(string place, Exception? cause) => new(place, cause);
}

/// <summary>One personal token as a line. Additions only.</summary>
internal sealed record PersonalTokenLine(
    string? Id, string? Fingerprint, string? Issuer, string? Subject, string? Name, string? Space, string? Permission, string? CreatedAt, string? LastDay);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PersonalTokenLine))]
internal sealed partial class PersonalTokenLineJson : JsonSerializerContext;
