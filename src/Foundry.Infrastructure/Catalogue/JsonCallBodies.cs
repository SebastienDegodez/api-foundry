using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ICallBodies"/> (FR-501): the body of a call as JSON, its texts written as they are. A field typed
/// whole, as JSON, that is no JSON is refused with <see cref="CallArgumentRefusedException"/>.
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

    public CallErrorViewModel ErrorOf(string body) => new(null, null);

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
