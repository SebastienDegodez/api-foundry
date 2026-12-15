using Foundry.Application.PipelineGeneration;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Adds entries of a proposal to a file of Microcks keyed by <c>operations</c> as text, as <c>merge-examples.py</c> of
/// microcks-agentic-toolkit does for the APIExamples file, and as the APIMetadata file takes its dispatchers (#626): each
/// entry is copied from the proposal as Foundry wrote it, at the indentation of the file, at the end of its operation or in a
/// new operation at the end of <c>operations</c>, and no line of the file changes, so that a review shows only the lines
/// added. A file the text merge cannot handle is refused (<see cref="ExamplesFileNotMergeableException"/>).
/// </summary>
internal static class OperationsTextMerge
{
    private const int OperationColumn = 2;

    /// <summary>
    /// The target's text with the added entries of the proposal inserted, none of the target's lines changed: each entry
    /// <paramref name="added"/> tells by its operation and its name is copied from the proposal at the indentation of the
    /// target, at the end of its operation, or in a new operation at the end of <c>operations</c>.
    /// </summary>
    public static string IntoExisting(ApiExamplesLayout target, ApiExamplesLayout proposal, Func<string, string, bool> added)
    {
        RefuseFlowOperations(target);
        var insertions = new Dictionary<int, List<string>>();
        var operationColumn = target.Operations.Select(operation => operation.Column).DefaultIfEmpty(OperationColumn).Min();
        var appended = new List<string>();
        foreach (var operation in proposal.Operations.Where(operation => operation.Entries.Any(entry => added(operation.Key, entry.Name))))
        {
            var exampleColumn = operation.Entries.Min(entry => entry.Column);
            var examples = operation.Entries.Where(entry => added(operation.Key, entry.Name))
                .SelectMany(entry => proposal.Block(entry.Line)).ToList();
            if (target.Operation(operation.Key) is { } existing)
            {
                var column = existing.IsBlockMapping()
                    ? existing.Entries.Select(entry => entry.Column).DefaultIfEmpty(existing.Column + 2).Min()
                    // Stryker disable once String : the reason is for the logs, the command line words the refusal
                    : throw new ExamplesFileNotMergeableException($"the entries of {operation.Key} are not a block mapping");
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

        return string.Concat(Enumerable.Range(0, lines.Count + 1)
            .SelectMany(number => insertions.GetValueOrDefault(number, []).Concat(number < lines.Count ? [lines[number]] : [])));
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
}
