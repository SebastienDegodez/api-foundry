using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The revocation of a personal token as one JSON line (A6.4), the same in the file and in the database of the state: the identifier of the
/// token, who revoked it and when. In the file it follows the token in the same journal: a version that does not know it refuses every
/// token rather than accept a revoked one.
/// </summary>
internal static class TokenRevocationLines
{
    internal static string LineOf(PersonalTokenId token, TokenRevocation revocation) => JsonSerializer.Serialize(
        new TokenRevocationLine(token.Text, revocation.Person, StoreFiles.InstantText(revocation.At)), TokenRevocationLineJson.Default.TokenRevocationLine);

    /// <summary>Whether this line of the journal is a revocation, well written or not, and no token.</summary>
    internal static bool IsRevocation(string line)
    {
        // The lines of the tokens, most of them, are parsed once: only a line that has the word is read to tell.
        if (!line.Contains("\"revoked\"", StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            using var read = JsonDocument.Parse(line);
            return read.RootElement.ValueKind == JsonValueKind.Object && read.RootElement.TryGetProperty("revoked", out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>The token a line revokes, by whom and when.</summary>
    /// <exception cref="InvalidDataException">The line cannot be read: its message is the <paramref name="place"/> of the line.</exception>
    internal static (PersonalTokenId Token, TokenRevocation Revocation) RevocationOf(string line, string place)
    {
        try
        {
            return JsonSerializer.Deserialize(line, TokenRevocationLineJson.Default.TokenRevocationLine) is { Revoked: { } token, By: { Length: > 0 } person, At: { } at }
                && Guid.TryParse(token, out var id)
                ? (new PersonalTokenId(id), new TokenRevocation(person, StoreFiles.Instant(at)))
                : throw new InvalidDataException(place);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw new InvalidDataException(place, error);
        }
    }
}

/// <summary>One revocation as a line. Additions only.</summary>
internal sealed record TokenRevocationLine(string? Revoked, string? By, string? At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TokenRevocationLine))]
internal sealed partial class TokenRevocationLineJson : JsonSerializerContext;
