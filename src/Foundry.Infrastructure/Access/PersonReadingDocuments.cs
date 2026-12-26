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

    /// <summary>The reading of a document, that of the person of this key.</summary>
    /// <exception cref="InvalidDataException">The document cannot be read: it gives no group, rather than some.</exception>
    internal static PersonReading ReadingOf(string text, string person)
    {
        try
        {
            return JsonSerializer.Deserialize(text, PersonReadingJson.Default.PersonReadingDocument) is { Issuer: { } issuer, Subject: { } subject, Login: { } login, Groups: { } groups, ReadAt: { } at } read
                ? new PersonReading(new IdentifiedPerson(new PersonId(issuer, subject), new PersonStanding(login, HoldersOf(groups, read.Email))), StoreFiles.Instant(at))
                : throw Unreadable(person, null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(person, error);
        }
    }

    private static IReadOnlyList<RoleHolder> HoldersOf(IReadOnlyList<string> groups, string? email) =>
        [.. groups.Select(GroupName.Named).OfType<RoleHolder>(), .. new[] { PersonEmail.Named(email) }.OfType<RoleHolder>()];

    private static InvalidDataException Unreadable(string person, Exception? cause) => new($"the last reading of the person {person}", cause);
}

/// <summary>The last reading of a person as a document. Additions only.</summary>
internal sealed record PersonReadingDocument(string? Issuer, string? Subject, string? Login, IReadOnlyList<string>? Groups, string? Email, string? ReadAt);

/// <summary>The JSON of a document, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PersonReadingDocument))]
internal sealed partial class PersonReadingJson : JsonSerializerContext;
