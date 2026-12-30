using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ExampleCorrection;

/// <summary>
/// Writes a correction into the example of a review item in APIExamples <c>v1alpha1</c> files (E5.1): the value at the
/// correction's path (<c>request.body.price</c>, <c>response.body[0].name</c>) under <c>operations.&lt;VERB /path&gt;.&lt;item
/// name&gt;</c> becomes the new value, written as the YAML of its JSON when it is wholly JSON (<c>0.10</c>, <c>"XL"</c>,
/// <c>{"amount": 1}</c>), as a text otherwise (<c>12 monkeys</c> stays a text, never the number 12); a header is always written as the text it is sent as (<see cref="SentHeader"/>). A member the path names
/// and the example lacks is added, with the objects that lead to it; a path through a value that holds no member, or past
/// the end of a list, is refused (<see cref="CorrectedPathNotWritableException"/>) before anything is written. A file that
/// does not hold the item's example is delivered as proposed; an edited one is emitted again from its YAML node tree after
/// the comment lines that opened it, as the rejection filter does.
/// </summary>
internal sealed class YamlExampleCorrector : IExampleCorrector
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

        Write(example, correction.Path.Text, Written(correction.Path.Text, correction.Value.Text));
        return new ProposedFile(file.Path, ProposedYaml.Written(file.Content, stream));
    }

    /// <summary>The value as the file writes it at that place: a header as text, the content of a message as Microcks sends it.</summary>
    private static YamlNode Written(string path, string typed) => path switch
    {
        _ when SentHeader.IsAt(path) => JsonAsYaml.Text(SentHeader.Of(typed)),
        MessagePayload.Place => MessagePayload.Written(typed),
        _ => Value(typed),
    };

    private static YamlMappingNode? Example(YamlMappingNode? operations, ReviewItemKey key) =>
        operations is not null
        && operations.Children.TryGetValue(new YamlScalarNode(key.Operation.InExamplesFile()), out var operation)
        && operation is YamlMappingNode examples
        && examples.Children.TryGetValue(new YamlScalarNode(key.ItemName.Value), out var example)
            ? example as YamlMappingNode
            : null;

    /// <summary>Writes the value at the path; every step is checked before the last one writes.</summary>
    private static void Write(YamlNode example, string path, YamlNode value)
    {
        var segments = ExampleSegment.Of(path);
        if (segments.Count == 0)
        {
            throw new CorrectedPathNotWritableException(path);
        }

        var parent = segments.SkipLast(1).Aggregate(example, (node, segment) => Child(node, segment, path));
        Set(parent, segments[^1], value, path);
    }

    private static YamlNode Child(YamlNode parent, ExampleSegment segment, string path)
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

    private static void Set(YamlNode parent, ExampleSegment segment, YamlNode value, string path)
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
    private static YamlMappingNode Members(YamlNode parent, ExampleSegment segment, string path) =>
        parent is YamlMappingNode members && segment.Name is not null
            ? members
            : throw new CorrectedPathNotWritableException(path);

    /// <summary>The position an index names in a list, within its bounds.</summary>
    private static int Index(YamlSequenceNode list, ExampleSegment segment, string path) =>
        segment.IsIndex && segment.Index < list.Children.Count
            ? segment.Index
            : throw new CorrectedPathNotWritableException(path);

    /// <summary>The value as the YAML of its JSON; as a text when it is not wholly JSON.</summary>
    private static YamlNode Value(string text) => JsonAsYaml.Parsed(text) ?? JsonAsYaml.Text(text);
}
