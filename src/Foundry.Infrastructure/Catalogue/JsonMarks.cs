using System.Globalization;
using System.Text.Json;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The writing of a JSON document where <see cref="RecetteSecret.Mark"/> stands for what repeats a part of a secret (NFR-04): a
/// text, a number or a literal; a name, looked at with the path the line of <c>foundry call</c> shows it under, a second one in
/// the same object numbered so that no member is lost (<c>***</c>, <c>*** 2</c>). A text that cannot be decoded throws
/// <see cref="InvalidOperationException"/>, as .NET does.
/// </summary>
internal sealed class JsonMarks(RecetteSecret secret)
{
    /// <summary>Whether a mark was written.</summary>
    public bool Any { get; private set; }

    public void Write(Utf8JsonWriter writer, JsonElement root) => Write(writer, root, string.Empty);

    private void Write(Utf8JsonWriter writer, JsonElement element, string path)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                WriteMembers(writer, element, path);
                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                element.EnumerateArray().ToList().ForEach(item => Write(writer, item, string.Empty));
                writer.WriteEndArray();
                break;
            case JsonValueKind.String when !IsMarked(element.GetString()!):
                writer.WriteStringValue(element.GetString());
                break;
            case not JsonValueKind.String when !IsMarked(element.GetRawText()):
                writer.WriteRawValue(element.GetRawText());
                break;
            default:
                writer.WriteStringValue(RecetteSecret.Mark);
                break;
        }
    }

    private void WriteMembers(Utf8JsonWriter writer, JsonElement element, string path)
    {
        var marks = 0;
        foreach (var member in element.EnumerateObject())
        {
            var name = IsMarked(path + member.Name) ? Numbered(++marks) : member.Name;
            writer.WritePropertyName(name);
            Write(writer, member.Value, path + name + ".");
        }
    }

    private static string Numbered(int mark) => mark == 1 ? RecetteSecret.Mark : RecetteSecret.Mark + " " + mark.ToString(CultureInfo.InvariantCulture);

    private bool IsMarked(string text)
    {
        var repeated = secret.IsRepeatedIn(text);
        Any |= repeated;
        return repeated;
    }
}
