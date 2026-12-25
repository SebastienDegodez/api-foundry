using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// What the identity provider last said of a person as one JSON document (A6.1), the same in the files and in the database of the state:
/// the issuer and the identifier of the person, their name, their groups, their address when it is verified, and when it was read.
/// </summary>
internal static class PersonReadingDocuments
{
    internal static string TextOf(PersonReading reading)
    {
        var (((issuer, subject), (login, holders)), at) = reading;
        return JsonSerializer.Serialize(
            new PersonReadingDocument(issuer, subject, login, [.. holders.OfType<GroupName>().Select(group => group.Value)], holders.OfType<PersonEmail>().FirstOrDefault()?.Value, StoreFiles.InstantText(at)),
            PersonReadingJson.Default.PersonReadingDocument);
    }

    /// <exception cref="InvalidDataException">The document cannot be read: it gives no group, rather than some.</exception>
    internal static PersonReading ReadingOf(string text)
    {
        try
        {
            return JsonSerializer.Deserialize(text, PersonReadingJson.Default.PersonReadingDocument) is { Subject: { } subject, Login: { } login, Groups: { } groups, ReadAt: { } at } read
                ? new PersonReading(new IdentifiedPerson(new PersonId(read.Issuer, subject), new PersonStanding(login,
                    [.. groups.Select(GroupName.Named).OfType<RoleHolder>(), .. PersonEmail.Named(read.Email) is { } address ? new RoleHolder[] { address } : []])), StoreFiles.Instant(at))
                : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(error);
        }
    }

    private static InvalidDataException Unreadable(Exception? cause) => new("the last reading of a person cannot be read", cause);
}

/// <summary>The last reading of a person as a document. Additions only.</summary>
internal sealed record PersonReadingDocument(string? Issuer, string? Subject, string? Login, IReadOnlyList<string>? Groups, string? Email, string? ReadAt);

/// <summary>The JSON of a document, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PersonReadingDocument))]
internal sealed partial class PersonReadingJson : JsonSerializerContext;
