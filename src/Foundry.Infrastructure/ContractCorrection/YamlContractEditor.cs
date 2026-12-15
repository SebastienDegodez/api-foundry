using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using YamlDotNet.Core;

namespace Foundry.Infrastructure.ContractCorrection;

/// <summary>
/// The minimal patch of a contract (E1.15): applies the corrections the domain decided to the original text, at the
/// positions of the YAML node tree, without ever re-serialising the document. A reference is replaced inside its own
/// value, quotes and trailing comment kept; a response is inserted as new lines after the last line of the operation's
/// responses, with the indentation and key quotes of its siblings. Every other line, its comments, <c>$ref</c> and
/// <c>x-*</c> extensions, and the line endings and final line ending of the file, stay byte for byte. An edit whose
/// place is not written in block YAML (a JSON contract, a flow mapping <c>{…}</c>), written through an alias
/// (<c>*name</c>, whose node is placed at its anchor) or no longer found is refused; the others are applied. Lines are
/// cut at every YAML line break (also at U+0085, U+2028 and U+2029), so that the parser's line numbers name the same
/// lines. A patch whose text could no longer be read is refused whole. A text the audit could not read is refused with
/// <see cref="ContractNotReadableException"/>, with the same limits as <see cref="YamlContractOutlines"/>.
/// </summary>
internal sealed class YamlContractEditor : IContractEditor
{
    private readonly YamlContractOutlines outlines = new();

    public EditedContract Edit(string content, IReadOnlyList<IContractEdit> edits)
    {
        outlines.Outline(content);
        var root = Root(content);
        var text = TextLines.Of(content);
        var refused = new List<IContractEdit>();
        var replacements = new List<Replacement>();
        var lineChanges = new List<ILineChange>();
        var spans = new HashSet<(int, int)>();
        var traffic = new TrafficEdits(root, text);
        foreach (var edit in edits)
        {
            var planned = edit switch
            {
                ReferenceReplacement replacement => Replacing(root, text, replacement) is { } span
                    && spans.Add((span.Line, span.Start)) && Added(replacements, span),
                ResponseAddition addition => Inserting(root, text, addition) is { } insertion && Added(lineChanges, insertion),
                EnumExtension extension => traffic.Enumeration(extension) is { } change && spans.Add(change.Place) && change.Into(replacements, lineChanges),
                RequiredRelease release => traffic.Release(release) is { } change && spans.Add(change.Place) && change.Into(replacements, lineChanges),
                StatusDeclaration declaration => traffic.Status(declaration) is { } insertion && Added(lineChanges, insertion),
                OperationAddition addition => traffic.Operation(addition) is { } change && change.Into(replacements, lineChanges),
                LinkAddition addition => traffic.Link(addition),
                _ => false,
            };
            if (!planned)
            {
                refused.Add(edit);
            }
        }
        lineChanges.AddRange(traffic.PathItems());
        lineChanges.AddRange(traffic.ResponseLinks());
        foreach (var replacement in replacements.OrderByDescending(found => found.Line).ThenByDescending(found => found.Start))
        {
            text.Replace(replacement);
        }
        foreach (var change in Applied(lineChanges))
        {
            change.ApplyTo(text);
        }
        var kept = edits.Where(edit => !refused.Contains(edit)).ToList();
        return Readable(text.Joined()) is { } revised && Intended(revised, kept)
            ? new EditedContract(revised, [.. refused])
            : new EditedContract(content, [.. edits]);
    }

    /// <summary>
    /// The line changes in the order they apply: from the last line up; at one line, a removal after the insertions, and
    /// the insertions from the outermost to the deepest, each in the reverse of its planning, so that the text after a
    /// line reads deepest first, as YAML nests it (the value at the end of an enumeration before the response after it,
    /// before the operation after both), each in the order it was planned.
    /// </summary>
    internal static IReadOnlyList<ILineChange> Applied(IReadOnlyList<ILineChange> changes) =>
        [.. Enumerable.Range(0, changes.Count)
            .OrderByDescending(index => changes[index].Line)
            .ThenByDescending(index => changes[index].Order)
            .ThenBy(index => changes[index].Depth)
            .ThenByDescending(index => index)
            .Select(index => changes[index])];

    private static bool Added<T>(List<T> into, T change)
    {
        into.Add(change);
        return true;
    }

    /// <summary>
    /// Whether the patched text holds what each kept edit meant: the values in the enumeration, the name out of its
    /// list, the response, the operation. A text where a line landed elsewhere (a value folded into the scalar above it)
    /// is not one.
    /// </summary>
    private static bool Intended(string revised, List<IContractEdit> kept)
    {
        var patched = new TrafficEdits(Root(revised), TextLines.Of(revised));
        return kept.All(patched.Holds);
    }

    /// <summary>The patched text, when the audit can still read it: else none.</summary>
    private string? Readable(string revised)
    {
        try
        {
            outlines.Outline(revised);
            Root(revised);
            return revised;
        }
        catch (Exception unreadable) when (unreadable is ContractNotReadableException or YamlException)
        {
            return null;
        }
    }

    private static MarkedMapping Root(string content)
    {
        try
        {
            return YamlNodes.Mapping(MarkedYamlTree.Compose(content)) ?? throw new ContractNotReadableException();
        }
        catch (YamlException)
        {
            return YamlNodes.Mapping(MarkedYamlTree.Compose(content.Replace('\t', ' '))) ?? throw new ContractNotReadableException();
        }
    }

    /// <summary>The value of the <c>$ref</c> written at that line with that target, when it fits on one line and holds the target as written.</summary>
    private static Replacement? Replacing(MarkedMapping root, TextLines text, ReferenceReplacement edit)
    {
        var line = edit.Line().Number - 1;
        var target = edit.Reference.Target;
        var value = Tuples(root)
            .Where(tuple => "$ref" == (YamlNodes.Scalar(tuple.Key) ?? string.Empty))
            .Where(tuple => tuple.Key.Start.Line == line)
            .Where(tuple => tuple.Written)
            .Select(tuple => tuple.Value)
            .OfType<MarkedScalar>()
            .Where(scalar => target == scalar.Value)
            .Where(scalar => scalar.Start.Line == line)
            .FirstOrDefault(scalar => scalar.End.Line == line);
        return value is null ? null : text.Replacement(value.Start, value.End, target, edit.Corrected);
    }

    /// <summary>The lines of the response after the last line of the operation's responses, when they are written in block YAML, each node at its own place.</summary>
    private static Insertion? Inserting(MarkedMapping root, TextLines text, ResponseAddition edit)
    {
        var line = edit.Line().Number - 1;
        var method = (edit.Operation.Site.Name.Split(' ', 2)[0]).ToLowerInvariant();
        var paths = YamlNodes.Mapping(YamlNodes.Entry(root, "paths")?.Value);
        var operation = (paths?.Entries ?? [])
            .Where(path => path.Written)
            .Select(path => YamlNodes.Mapping(path.Value))
            .OfType<MarkedMapping>()
            .SelectMany(item => item.Entries)
            .Where(tuple => method == YamlNodes.Scalar(tuple.Key))
            .Where(tuple => tuple.Key.Start.Line == line)
            .Where(tuple => tuple.Written)
            .FirstOrDefault();
        return YamlNodes.Mapping(operation?.Value) is { } found && YamlNodes.Responses(found) is { } responses
            ? YamlNodes.ResponseInsertion(responses, text, edit.Response)
            : null;
    }

    private static IEnumerable<MarkedEntry> Tuples(MarkedNode node)
    {
        if (node is MarkedMapping mapping)
        {
            return mapping.Entries.SelectMany(tuple => new[] { tuple }.Concat(Tuples(tuple.Value)));
        }
        return node is MarkedSequence sequence ? sequence.Items.SelectMany(Tuples) : [];
    }
}
