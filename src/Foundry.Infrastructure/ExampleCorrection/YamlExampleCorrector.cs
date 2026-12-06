using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ExampleCorrection;

/// <summary>
/// Writes a correction into the example of a review item in APIExamples <c>v1alpha1</c> files (E5.1): the value at the
/// correction's path (<c>request.body.price</c>, <c>response.body[0].name</c>) under <c>operations.&lt;VERB /path&gt;.&lt;item
/// name&gt;</c> becomes the new value, written as the YAML of its JSON when it is wholly JSON (<c>0.10</c>, <c>"XL"</c>,
/// <c>{"amount": 1}</c>), as a text otherwise (<c>12 monkeys</c> stays a text, never the number 12). A member the path names
/// and the example lacks is added, with the objects that lead to it; a path through a value that holds no member, or past
/// the end of a list, is refused (<see cref="CorrectedPathNotWritableException"/>) before anything is written. A file that
/// does not hold the item's example is delivered as proposed; an edited one is emitted again from its YAML node tree after
/// the comment lines that opened it, as the rejection filter does.
/// </summary>
public sealed partial class YamlExampleCorrector : IExampleCorrector
{
    public ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(correction);
        return new ProposedFiles(files.Select(file => Corrected(file, key, correction)).ToList());
    }

    private static ProposedFile Corrected(ProposedFile file, ReviewItemKey key, Correction correction)
    {
        var stream = ProposedYaml.Read(file.Content);
        if (Example(ProposedYaml.Operations(stream), key) is not { } example)
        {
            return file;
        }

        Write(example, correction.Path.Text, Value(correction.Value.Text));
        return new ProposedFile(file.Path, ProposedYaml.Written(file.Content, stream));
    }

    private static YamlMappingNode? Example(YamlMappingNode? operations, ReviewItemKey key) =>
        operations is not null
        && operations.Children.TryGetValue(new YamlScalarNode(key.Operation.Value), out var operation)
        && operation is YamlMappingNode examples
        && examples.Children.TryGetValue(new YamlScalarNode(key.ItemName.Value), out var example)
            ? example as YamlMappingNode
            : null;

    /// <summary>Writes the value at the path; every step is checked before the last one writes.</summary>
    private static void Write(YamlNode example, string path, YamlNode value)
    {
        var segments = Segments(path);
        if (segments.Count == 0)
        {
            throw new CorrectedPathNotWritableException(path);
        }

        var parent = segments.SkipLast(1).Aggregate(example, (node, segment) => Child(node, segment, path));
        Set(parent, segments[^1], value, path);
    }

    /// <summary>The names and indexes of a path: <c>response.body[0].name</c> is <c>response</c>, <c>body</c>, <c>[0]</c>, <c>name</c>.</summary>
    private static List<Segment> Segments(string path) =>
        [.. SegmentPattern().Matches(path).Select(match => match.Groups["name"].Success
            ? new Segment(match.Groups["name"].Value, null)
            : new Segment(null, match.Groups["index"].Value))];

    private static YamlNode Child(YamlNode parent, Segment segment, string path)
    {
        if (parent is YamlSequenceNode list)
        {
            return list.Children[Index(list, segment, path)];
        }

        var members = Members(parent, segment, path);
        var name = new YamlScalarNode(segment.Name);
        if (!members.Children.TryGetValue(name, out var child))
        {
            child = new YamlMappingNode();
            members.Add(JsonAsYaml.Text(segment.Name!), child);
        }

        return child;
    }

    private static void Set(YamlNode parent, Segment segment, YamlNode value, string path)
    {
        if (parent is YamlSequenceNode list)
        {
            list.Children[Index(list, segment, path)] = value;
            return;
        }

        var members = Members(parent, segment, path);
        var name = new YamlScalarNode(segment.Name);
        if (members.Children.Keys.FirstOrDefault(name.Equals) is { } stored)
        {
            members.Children[stored] = value;
            return;
        }

        members.Add(JsonAsYaml.Text(segment.Name!), value);
    }

    /// <summary>The object a name leads into; a list or a scalar holds no member.</summary>
    private static YamlMappingNode Members(YamlNode parent, Segment segment, string path) =>
        parent is YamlMappingNode members && segment.Name is not null
            ? members
            : throw new CorrectedPathNotWritableException(path);

    /// <summary>The position an index names in a list, within its bounds.</summary>
    private static int Index(YamlSequenceNode list, Segment segment, string path) =>
        int.TryParse(segment.Index, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < list.Children.Count
            ? index
            : throw new CorrectedPathNotWritableException(path);

    /// <summary>The value as the YAML of its JSON; as a text when it is not wholly JSON.</summary>
    private static YamlNode Value(string text) => JsonAsYaml.Parsed(text) ?? JsonAsYaml.Text(text);

    /// <summary>One step of a path: a member's name, or a list's index.</summary>
    private readonly record struct Segment(string? Name, string? Index);

    [GeneratedRegex(@"(?<name>[^.\[\]]+)|\[(?<index>[0-9]+)\]", RegexOptions.CultureInvariant)]
    private static partial Regex SegmentPattern();
}
