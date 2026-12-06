using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.GeneratedDocuments;

/// <summary>
/// Writes a generated document as YAML text with YamlDotNet's emitter: keys in their order, no document start marker, no
/// line folded, a line feed after each line. A text is written plain only when it reads back as that very text: one that a
/// YAML 1.1 or 1.2 reader would take for a number, a boolean or <c>null</c> (<c>201</c>, <c>3.1.0</c>, <c>on</c>), or
/// that is empty, is double-quoted, so that a name taken from traffic always reads back as that name; the emitter quotes
/// the others it cannot write plain.
/// </summary>
public sealed class YamlGeneratedDocuments : IGeneratedDocumentWriterGateway
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "null", "true", "false", "yes", "no", "on", "off", "y", "n",
    };

    public string Write(DocumentMapping document)
    {
        using var text = new StringWriter(CultureInfo.InvariantCulture) { NewLine = "\n" };
        var emitter = new Emitter(text, new EmitterSettings(2, int.MaxValue, false, 1024, newLine: "\n"));
        emitter.Emit(new StreamStart());
        emitter.Emit(new DocumentStart(null, null, true));
        Emit(emitter, document);
        emitter.Emit(new DocumentEnd(true));
        emitter.Emit(new StreamEnd());
        return text.ToString();
    }

    private static void Emit(IEmitter emitter, IDocumentNode node)
    {
        switch (node)
        {
            case DocumentMapping mapping:
                Emit(emitter, mapping);
                break;
            case DocumentSequence sequence:
                Emit(emitter, sequence);
                break;
            case DocumentText text:
                emitter.Emit(Text(text.Value));
                break;
            case DocumentNumber number:
                emitter.Emit(Plain(number.Value.ToString(CultureInfo.InvariantCulture)));
                break;
            case DocumentFlag flag:
                emitter.Emit(Plain(flag.Value ? "true" : "false"));
                break;
            default:
                throw new ArgumentException("Unknown document node " + node.GetType().Name, nameof(node));
        }
    }

    private static void Emit(IEmitter emitter, DocumentMapping mapping)
    {
        emitter.Emit(new MappingStart(null, null, true, MappingStyle.Block));
        foreach (var (key, value) in mapping.Entries)
        {
            emitter.Emit(Text(key));
            Emit(emitter, value);
        }

        emitter.Emit(new MappingEnd());
    }

    private static void Emit(IEmitter emitter, DocumentSequence sequence)
    {
        emitter.Emit(new SequenceStart(null, null, true, SequenceStyle.Block));
        foreach (var element in sequence.Elements)
        {
            Emit(emitter, element);
        }

        emitter.Emit(new SequenceEnd());
    }

    private static Scalar Plain(string value) => new(null, null, value, ScalarStyle.Plain, true, false);

    private static Scalar Text(string value) =>
        new(null, null, value, ReadsAsText(value) ? ScalarStyle.Any : ScalarStyle.DoubleQuoted, true, true);

    /// <summary>Whether a plain scalar of that text reads back as a string: not empty, not a word or number YAML resolves.</summary>
    private static bool ReadsAsText(string value) =>
        value.Length > 0 && !Reserved.Contains(value) && !"0123456789+-.~".Contains(value[0], StringComparison.Ordinal);
}
