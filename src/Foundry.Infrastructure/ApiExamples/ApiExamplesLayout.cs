using Foundry.Application.PipelineGeneration;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Where each operation and each example of a block-style APIExamples text starts and ends, by line, read from the marks
/// of its YAML nodes: the merge copies and inserts whole lines, so that the lines already in a file (their comments,
/// quotes and order) stay as they are. Lines and columns count from 0; each line keeps its line break.
/// </summary>
internal sealed class ApiExamplesLayout
{
    private readonly int[] starts;

    private ApiExamplesLayout(IReadOnlyList<string> lines, YamlScalarNode? key, YamlNode? node, IReadOnlyList<OperationLayout> operations, IReadOnlyList<int> outer)
    {
        Lines = lines;
        Key = key;
        Node = node;
        Operations = operations;
        Outer = outer;
        starts = [.. outer.Concat(operations.SelectMany(operation => operation.Entries.Select(entry => entry.Line))).Distinct().Order()];
    }

    public IReadOnlyList<string> Lines { get; }

    /// <summary>The <c>operations</c> key, none when the text has none.</summary>
    public YamlScalarNode? Key { get; }

    /// <summary>The value of <c>operations</c>, none when the text has none.</summary>
    public YamlNode? Node { get; }

    public IReadOnlyList<OperationLayout> Operations { get; }

    /// <summary>The lines where a top-level key or an operation starts.</summary>
    public IReadOnlyList<int> Outer { get; }

    /// <summary>The layout of one YAML document whose root is a mapping; refused otherwise.</summary>
    public static ApiExamplesLayout Of(string text)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(text));
        if (stream.Documents.Count != 1 || stream.Documents[0].RootNode is not YamlMappingNode root)
        {
            // Stryker disable once String : the reason is for the logs, the command line words the refusal
            throw new ExamplesFileNotMergeableException("not one YAML document whose root is a mapping");
        }

        var tops = root.Children.Keys.Select(Line).ToList();
        var (key, node) = root.Children.FirstOrDefault(child => child.Key is YamlScalarNode { Value: "operations" });
        var operations = node is YamlMappingNode mapping ? [.. mapping.Children.Select(Operation)] : new List<OperationLayout>();
        return new ApiExamplesLayout(LinesOf(text), (YamlScalarNode?)key, node, operations, [.. tops.Concat(operations.Select(operation => operation.Line))]);
    }

    /// <summary>The operation of this key, none when the text does not name it.</summary>
    public OperationLayout? Operation(string key) => Operations.FirstOrDefault(operation => operation.Key == key);

    /// <summary>
    /// The line after the last content line of the entry that starts at <paramref name="line"/>, trailing blank lines and
    /// document ends left out: an example by default, an operation or a top-level key with <paramref name="outer"/>.
    /// </summary>
    public int End(int line, bool outer = false)
    {
        var following = (outer ? Outer : starts).Where(start => start > line).DefaultIfEmpty(Lines.Count).Min();
        var end = following;
        while (end > line + 1 && Lines[end - 1].Trim() is "" or "...")
        {
            end--;
        }

        return end;
    }

    /// <summary>The lines of the example that starts at this line.</summary>
    public IEnumerable<string> Block(int line) => Lines.Take(End(line)).Skip(line);

    private static OperationLayout Operation(KeyValuePair<YamlNode, YamlNode> operation)
    {
        IReadOnlyList<EntryLayout> entries = operation.Value is YamlMappingNode examples
            ? [.. examples.Children.Keys.Select(name => new EntryLayout(((YamlScalarNode)name).Value ?? string.Empty, Line(name), Column(name)))]
            : [];
        return new OperationLayout(((YamlScalarNode)operation.Key).Value ?? string.Empty, Line(operation.Key), Column(operation.Key), operation.Value, entries);
    }

    /// <summary>The line this node starts at, counted from 0.</summary>
    public static int Line(YamlNode node) => (int)node.Start.Line - 1;

    private static int Column(YamlNode node) => (int)node.Start.Column - 1;

    /// <summary>The lines of the text, each with its line break; the last one without, when the text does not end with one.</summary>
    private static List<string> LinesOf(string text)
    {
        var lines = new List<string>();
        var start = 0;
        for (var end = text.IndexOf('\n', start); end >= 0; end = text.IndexOf('\n', start))
        {
            lines.Add(text[start..(end + 1)]);
            start = end + 1;
        }

        if (start < text.Length)
        {
            lines.Add(text[start..]);
        }

        return lines;
    }
}

/// <summary>An operation of an APIExamples text: its key, where the key starts, its examples node and each example's name and start.</summary>
internal sealed record OperationLayout(string Key, int Line, int Column, YamlNode Examples, IReadOnlyList<EntryLayout> Entries)
{
    /// <summary>Whether its examples are written as a block mapping, the only one the text merge adds to.</summary>
    public bool IsBlockMapping() => Examples is YamlMappingNode { Style: not MappingStyle.Flow };
}

/// <summary>An example of an operation: its name and where the name starts.</summary>
internal sealed record EntryLayout(string Name, int Line, int Column);
