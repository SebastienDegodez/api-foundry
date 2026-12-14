using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.GeneratedDocuments;

/// <summary>
/// Writes a generated document as YAML text with YamlDotNet's emitter: keys in their order, no document start marker, no
/// line folded, a line feed after each line. A text is written plain only when every YAML 1.1 and 1.2 reader reads it back
/// as that very text: a word of letters, digits, <c>_</c>, <c>.</c> and <c>-</c> starting with a letter or <c>_</c> that is
/// not a word YAML resolves (<c>on</c>, <c>null</c>…), or a version of three numbers (<c>3.1.0</c>). Anything else (a
/// number, <c>&lt;&lt;</c>, <c>=</c>, a tab, a line separator…) is double-quoted, its special characters escaped, so that
/// a name taken from traffic never changes the structure of the document and always reads back as that name.
/// </summary>
public sealed partial class YamlGeneratedDocuments : IGeneratedDocumentWriterGateway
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
        new(null, null, value, PlainSafe(value) ? ScalarStyle.Plain : ScalarStyle.DoubleQuoted, true, true);

    /// <summary>Whether a plain scalar of that text reads back as that string in any YAML reader (a whitelist).</summary>
    private static bool PlainSafe(string value) =>
        (PlainWord().IsMatch(value) && !Reserved.Contains(value)) || Version().IsMatch(value);

    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_.-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex PlainWord();

    [GeneratedRegex(@"\A[0-9]+\.[0-9]+\.[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex Version();

    /// <summary>The async twin of <see cref="Write"/>: the same YAML text, serialised in memory.</summary>
    public ValueTask<string> WriteAsync(DocumentMapping document, CancellationToken cancellationToken) => ValueTask.FromResult(Write(document));
}
