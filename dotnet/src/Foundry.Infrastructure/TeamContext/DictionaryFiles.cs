using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Translates the text of a dictionary file into a <see cref="TeamDictionary"/> (PRD §10). A CSV has one column: its first
/// non-blank line names the targeted field, each next non-blank line is one value, trimmed; a value between double quotes
/// is taken without them (<c>""</c> for a quote), any other value holds neither a comma nor a quote. A YAML file maps one
/// key, the targeted field, to a list of scalars, each kept as written (<c>9.90</c> stays <c>9.90</c>); an empty item
/// (<c>~</c>, <c>null</c> or nothing) is skipped like a blank CSV line. Any other shape, an alias included, is refused
/// with <see cref="DictionaryNotReadableException"/>.
/// </summary>
internal static class DictionaryFiles
{
    private const char ByteOrderMark = '﻿';
    private const char Quote = '"';

    public static TeamDictionary Csv(DictionaryName name, string content)
    {
        var cells = Lines(content.Replace(ByteOrderMark.ToString(), string.Empty, StringComparison.Ordinal))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Select(line => Cell(name, line))
            .ToList();
        return cells.Count == 0 ? throw new DictionaryNotReadableException(name) : new TeamDictionary(name, cells[0], cells.Skip(1));
    }

    /// <summary>Reads the YAML events themselves, so that a scalar keeps its text as written.</summary>
    public static TeamDictionary Yaml(DictionaryName name, string content)
    {
        try
        {
            return Read(name, new Parser(new StringReader(content)));
        }
        catch (Exception notYaml) when (notYaml is YamlException or InvalidOperationException or ArgumentException)
        {
            throw new DictionaryNotReadableException(name);
        }
    }

    private static TeamDictionary Read(DictionaryName name, Parser parser)
    {
        Expect<StreamStart>(name, parser);
        Expect<DocumentStart>(name, parser);
        Expect<MappingStart>(name, parser);
        var field = Expect<Scalar>(name, parser).Value;
        Expect<SequenceStart>(name, parser);
        var values = new List<string>();
        while (Next(name, parser) is not SequenceEnd)
        {
            values.AddRange(Item(name, parser.Current));
        }

        Expect<MappingEnd>(name, parser);
        Expect<DocumentEnd>(name, parser);
        Expect<StreamEnd>(name, parser);
        return new TeamDictionary(name, field, values);
    }

    /// <summary>A scalar is one value, but for an empty one; a collection or an alias is no item.</summary>
    private static IEnumerable<string> Item(DictionaryName name, ParsingEvent? read) =>
        read is Scalar scalar
            ? IsEmpty(scalar) ? [] : [scalar.Value]
            : throw new DictionaryNotReadableException(name);

    private static bool IsEmpty(Scalar scalar) =>
        scalar.Style == ScalarStyle.Plain && scalar.Value is "" or "~" or "null" or "Null" or "NULL";

    private static T Expect<T>(DictionaryName name, Parser parser)
        where T : ParsingEvent =>
        Next(name, parser) as T ?? throw new DictionaryNotReadableException(name);

    private static ParsingEvent Next(DictionaryName name, Parser parser) =>
        parser.MoveNext() ? parser.Current! : throw new DictionaryNotReadableException(name);

    private static IEnumerable<string> Lines(string text)
    {
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    /// <summary>One CSV cell: a quoted text, or a text without comma.</summary>
    private static string Cell(DictionaryName name, string line)
    {
        if (line.Length > 1 && line[0] == Quote && line[^1] == Quote)
        {
            var inner = line[1..^1];
            return inner.Replace("\"\"", string.Empty, StringComparison.Ordinal).Contains(Quote)
                ? throw new DictionaryNotReadableException(name)
                : inner.Replace("\"\"", "\"", StringComparison.Ordinal);
        }

        return line.Contains(',') || line.Contains(Quote) ? throw new DictionaryNotReadableException(name) : line;
    }
}
