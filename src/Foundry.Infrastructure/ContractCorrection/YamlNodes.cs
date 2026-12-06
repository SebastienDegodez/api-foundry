using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using YamlDotNet.Core;

namespace Foundry.Infrastructure.ContractCorrection;

/// <summary>What the editor reads of a marked tree: entries by key, the last line of a node, where a response is inserted.</summary>
internal static class YamlNodes
{
    public static MarkedEntry? Entry(MarkedMapping mapping, string key) =>
        mapping.Entries.FirstOrDefault(tuple => key == (Scalar(tuple.Key) ?? string.Empty)) is { Written: true } entry ? entry : null;

    public static MarkedMapping? Mapping(MarkedNode? node) => node as MarkedMapping;

    public static string? Scalar(MarkedNode? node) => (node as MarkedScalar)?.Value;

    /// <summary>The <c>responses</c> entry of an operation when it is a non-empty block mapping in a block operation.</summary>
    public static MarkedEntry? Responses(MarkedMapping operation)
    {
        static bool Block(MarkedEntry tuple) => tuple.Value is MarkedMapping { Block: true, Entries.Count: > 0 };
        return operation.Block
            ? operation.Entries.FirstOrDefault(tuple => "responses" == Scalar(tuple.Key) && tuple.Written && Block(tuple))
            : null;
    }

    /// <summary>The lines of the response after the last line of the operation's responses, each node at its own place.</summary>
    public static Insertion? ResponseInsertion(MarkedEntry responses, TextLines text, AddedResponse response)
    {
        var statuses = (MarkedMapping)responses.Value;
        if (statuses.Entries[0].Key is not MarkedScalar sibling || LastLine(statuses.Entries[^1], text) is not { } after || !text.Holds(after))
        {
            return null;
        }
        var indent = sibling.Start.Column;
        var step = indent - responses.Key.Start.Column;
        return new Insertion(
            after,
            [
                new string(' ', indent) + Quoted(response.Status, sibling.Style) + ":",
                new string(' ', indent + step) + "description: " + response.Description,
            ]);
    }

    /// <summary>
    /// The last line holding this entry's text: an alias written on the line of its key ends there (its node is the
    /// anchor's, written elsewhere), and an alias written on another line is refused; a block collection ends with its
    /// last entry, a scalar or a flow collection with its last character.
    /// </summary>
    public static int? LastLine(MarkedEntry entry, TextLines text)
    {
        if (!entry.Written)
        {
            var key = entry.Key.End;
            return text.AliasAfter(key) ? key.Line : null;
        }
        return LastLine(entry.Value, text);
    }

    public static int? LastLine(MarkedNode node, TextLines text)
    {
        if (node is MarkedMapping { Block: true, Entries.Count: > 0 } mapping)
        {
            return LastLine(mapping.Entries[^1], text);
        }
        if (node is MarkedSequence { Block: true, Items.Count: > 0 } sequence)
        {
            return LastItem(sequence) is { } item ? LastLine(item, text) : null;
        }
        var end = node.End;
        return end.Column == 0 && end.Line > node.Start.Line ? end.Line - 1 : end.Line;
    }

    /// <summary>A status written as its siblings are: plain, or in single or double quotes.</summary>
    private static string Quoted(string status, ScalarStyle style) =>
        style switch
        {
            ScalarStyle.SingleQuoted => "'" + status + "'",
            ScalarStyle.DoubleQuoted => "\"" + status + "\"",
            _ => status,
        };

    /// <summary>The last item of a block sequence, unless it is an alias.</summary>
    private static MarkedNode? LastItem(MarkedSequence sequence)
    {
        var items = sequence.Items;
        var floor = items.Count > 1 ? items[^2].End.Index : sequence.Start.Index;
        return items[^1].Start.Index >= floor ? items[^1] : null;
    }
}
