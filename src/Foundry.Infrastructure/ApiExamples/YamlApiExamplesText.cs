using Foundry.Application.PipelineGeneration;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Reads APIExamples texts, and adds examples to the API's examples file as text, as <c>merge-examples.py</c> of
/// microcks-agentic-toolkit does: each new example is copied from the proposal as Foundry wrote it, at the indentation of
/// the file, under its operation or in a new operation at the end of <c>operations</c>, and no line of the file changes,
/// so that a review shows only the lines added; a file it creates starts with the toolkit's header line. A file the text
/// merge cannot handle, or that names another API or version, is refused (<see cref="ExamplesFileNotMergeableException"/>).
/// </summary>
internal sealed class YamlApiExamplesText : IApiExamplesText
{
    private const string Kind = "APIExamples";
    private const string NewFileHeader = "# Proposed by API Foundry (level 1), review needed.\n";
    private const int OperationColumn = 2;

    public NamedExamplesFile? Read(string path, string content)
    {
        var stream = new YamlStream();
        try
        {
            stream.Load(new StringReader(content));
        }
        catch (YamlException)
        {
            return null;
        }

        return stream.Documents is [{ RootNode: YamlMappingNode root }] && Scalar(root, "kind") == Kind
            ? new NamedExamplesFile(Identity(root), [.. Examples(root, path)])
            : null;
    }

    public string Merged(ApiIdentity api, string? target, string proposal, ValueList<NamedExample> added)
    {
        if (target is not null && Read(string.Empty, target)?.Api != api)
        {
            // Stryker disable once String : the reason is for the logs, the command line words the refusal
            throw new ExamplesFileNotMergeableException($"it is not the APIExamples of {api.DisplayName()}");
        }

        var proposed = ApiExamplesLayout.Of(proposal);
        return string.Concat(target is null ? NewFile(proposed, added) : IntoExisting(ApiExamplesLayout.Of(target), proposed, added));
    }

    /// <summary>
    /// The proposal with only the added examples, the lines of the others, and of an operation left without any,
    /// dropped, under the header line <c>merge-examples.py</c> gives a file it creates. A file that exists never gets it.
    /// </summary>
    private static IEnumerable<string> NewFile(ApiExamplesLayout proposal, ValueList<NamedExample> added)
    {
        var dropped = new HashSet<int>();
        foreach (var operation in proposal.Operations)
        {
            var kept = operation.Entries.Where(entry => added.Contains(new NamedExample(new OperationKey(operation.Key), entry.Name))).ToList();
            var ranges = kept.Count == 0
                ? [(operation.Line, proposal.End(operation.Line, outer: true))]
                : operation.Entries.Except(kept).Select(entry => (entry.Line, proposal.End(entry.Line)));
            dropped.UnionWith(ranges.SelectMany(range => Enumerable.Range(range.Item1, range.Item2 - range.Item1)));
        }

        return proposal.Lines.Where((_, number) => !dropped.Contains(number)).Prepend(NewFileHeader);
    }

    /// <summary>The target's lines with the added examples of the proposal inserted, none of the target's changed.</summary>
    private static IEnumerable<string> IntoExisting(ApiExamplesLayout target, ApiExamplesLayout proposal, ValueList<NamedExample> added)
    {
        RefuseFlowOperations(target);
        var insertions = new Dictionary<int, List<string>>();
        var operationColumn = target.Operations.Select(operation => operation.Column).DefaultIfEmpty(OperationColumn).Min();
        var appended = new List<string>();
        foreach (var operation in proposal.Operations.Where(operation => added.Any(example => example.Operation.Value == operation.Key)))
        {
            var exampleColumn = operation.Entries.Min(entry => entry.Column);
            var examples = operation.Entries.Where(entry => added.Contains(new NamedExample(new OperationKey(operation.Key), entry.Name)))
                .SelectMany(entry => proposal.Block(entry.Line)).ToList();
            if (target.Operation(operation.Key) is { } existing)
            {
                var column = existing.IsBlockMapping()
                    ? existing.Entries.Select(entry => entry.Column).DefaultIfEmpty(existing.Column + 2).Min()
                    // Stryker disable once String : the reason is for the logs, the command line words the refusal
                    : throw new ExamplesFileNotMergeableException($"the examples of {operation.Key} are not a block mapping");
                At(insertions, target.End(existing.Line, outer: true)).AddRange(Ending(Shifted(examples, column - exampleColumn)));
                continue;
            }

            var by = operationColumn - operation.Column;
            appended.AddRange(Ending(Shifted([proposal.Lines[operation.Line], .. examples], by)));
        }

        var lines = target.Lines.ToList();
        Append(target, lines, insertions, appended);
        if (lines.Count > 0 && !lines[^1].EndsWith('\n'))
        {
            lines[^1] += "\n";
        }

        return Enumerable.Range(0, lines.Count + 1)
            .SelectMany(number => insertions.GetValueOrDefault(number, []).Concat(number < lines.Count ? [lines[number]] : []));
    }

    /// <summary>The new operations go after the last operation, or right under an <c>operations</c> without any, or in a new <c>operations</c> at the end.</summary>
    private static void Append(ApiExamplesLayout target, List<string> lines, Dictionary<int, List<string>> insertions, List<string> appended)
    {
        if (appended.Count == 0)
        {
            return;
        }

        if (target.Operations.Count > 0)
        {
            At(insertions, target.End(target.Operations.Max(operation => operation.Line), outer: true)).AddRange(appended);
            return;
        }

        if (target.Key is { } key)
        {
            var line = ApiExamplesLayout.Line(key);
            lines[line] = "operations:\n";
            At(insertions, target.End(line)).AddRange(appended);
            return;
        }

        At(insertions, lines.Count).AddRange(["operations:\n", .. appended]);
    }

    /// <summary>Only <c>operations</c> written as a block mapping, or empty, can take new lines.</summary>
    private static void RefuseFlowOperations(ApiExamplesLayout target)
    {
        var empty = target.Node is null
            || target.Node is YamlScalarNode { Value: "" or "~" or "null" }
            || (target.Node is YamlMappingNode { Children.Count: 0 } && target.Lines[ApiExamplesLayout.Line(target.Node)].Trim() == "operations: {}");
        if (!empty && target.Node is not YamlMappingNode { Style: not MappingStyle.Flow })
        {
            // Stryker disable once String : the reason is for the logs, the command line words the refusal
            throw new ExamplesFileNotMergeableException("its operations are not a block mapping");
        }
    }

    private static List<string> At(Dictionary<int, List<string>> insertions, int line)
    {
        if (!insertions.TryGetValue(line, out var lines))
        {
            lines = [];
            insertions[line] = lines;
        }

        return lines;
    }

    /// <summary>The lines indented <paramref name="by"/> more columns, fewer when negative; blank lines stay blank.</summary>
    private static IEnumerable<string> Shifted(IEnumerable<string> lines, int by) =>
        by >= 0
            ? lines.Select(line => line.Trim().Length > 0 ? new string(' ', by) + line : line)
            : lines.Select(line => line[..Math.Min(-by, line.Length)].Trim().Length == 0 ? line[Math.Min(-by, line.Length)..] : line.TrimStart());

    private static IEnumerable<string> Ending(IEnumerable<string> lines) => lines.Select(line => line.EndsWith('\n') ? line : line + "\n");

    private static ApiIdentity Identity(YamlMappingNode root)
    {
        var metadata = root.Children.TryGetValue("metadata", out var node) && node is YamlMappingNode mapping ? mapping : new YamlMappingNode();
        return ApiIdentity.Of(Scalar(metadata, "name") ?? string.Empty, Scalar(metadata, "version") ?? string.Empty);
    }

    private static IEnumerable<HeldExample> Examples(YamlMappingNode root, string path) =>
        root.Children.TryGetValue("operations", out var node) && node is YamlMappingNode operations
            ? operations.Children.Where(operation => operation is { Key: YamlScalarNode, Value: YamlMappingNode })
                .SelectMany(operation => ((YamlMappingNode)operation.Value).Children.Keys.OfType<YamlScalarNode>()
                    .Select(name => new HeldExample(new NamedExample(new OperationKey(((YamlScalarNode)operation.Key).Value ?? string.Empty), name.Value ?? string.Empty), path)))
            : [];

    private static string? Scalar(YamlMappingNode mapping, string key) =>
        mapping.Children.TryGetValue(key, out var node) && node is YamlScalarNode scalar ? scalar.Value : null;
}
