using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ICallBodies"/> (FR-501, FR-503): the body of a call as JSON, its texts written as they are. A field
/// typed whole, as JSON, that is no JSON is refused with <see cref="CallArgumentRefusedException"/>. The code and the message
/// of an error are the members <c>code</c> and <c>message</c> of the object its body is, and no other.
/// </summary>
internal sealed class JsonCallBodies : ICallBodies
{
    private const string Json = "JSON";

    private static readonly JsonWriterOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Written(CallValue? body)
    {
        if (body is null)
        {
            return string.Empty;
        }
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, Options))
        {
            Write(writer, body, "--");
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public CallErrorViewModel ErrorOf(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return new CallErrorViewModel(Named(document.RootElement, CallErrorViewModel.CodeMember), Named(document.RootElement, CallErrorViewModel.MessageMember));
        }
        catch (Exception unread) when (unread is JsonException or InvalidOperationException)
        {
            return new CallErrorViewModel(null, null);
        }
    }

    public IReadOnlyList<string> TextsOf(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return [.. Texts(document.RootElement, string.Empty)];
        }
        catch (Exception unread) when (unread is JsonException or InvalidOperationException)
        {
            return [];
        }
    }

    /// <summary>This value as text, when it is one, or the path of each member under it, and their own.</summary>
    private static IEnumerable<string> Texts(JsonElement element, string path) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(member => Texts(member.Value, path + member.Name + ".").Prepend(path + member.Name)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(item => Texts(item, path)),
        JsonValueKind.String => [element.GetString()!],
        _ => [],
    };

    /// <summary>The text or the number of this member of an object; none for any other value, or an empty text.</summary>
    private static string? Named(JsonElement body, string member) =>
        body.ValueKind == JsonValueKind.Object && body.TryGetProperty(member, out var value)
            && value.ValueKind is JsonValueKind.String or JsonValueKind.Number && value.ToString() is { Length: > 0 } text
            ? text
            : null;

    private static void Write(Utf8JsonWriter writer, CallValue value, string option)
    {
        switch (value)
        {
            case CallObject structure:
                writer.WriteStartObject();
                foreach (var member in structure.Members)
                {
                    writer.WritePropertyName(member.Name);
                    Write(writer, member.Value, (option == "--" ? option : option + ".") + member.Name);
                }
                writer.WriteEndObject();
                break;
            case CallList list:
                writer.WriteStartArray();
                list.Items.ToList().ForEach(item => Write(writer, item, option));
                writer.WriteEndArray();
                break;
            case CallText text:
                writer.WriteStringValue(text.Text);
                break;
            case CallLiteral literal:
                writer.WriteRawValue(Checked(literal.Text, option), skipInputValidation: true);
                break;
        }
    }

    private static string Checked(string json, string option)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return json;
        }
        catch (JsonException)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.NotOfKind, option, Json);
        }
    }
}
