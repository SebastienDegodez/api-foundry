using Foundry.Application.PipelineGeneration;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Reads APIExamples texts, and adds examples to the API's examples file as text, as <c>merge-examples.py</c> of
/// microcks-agentic-toolkit does: each new example is copied from the proposal as Foundry wrote it, at the indentation of
/// the file, under its operation or in a new operation at the end of <c>operations</c>, and no line of the file changes,
/// so that a review shows only the lines added (<see cref="OperationsTextMerge"/>); a file it creates starts with the
/// toolkit's header line. A file the text merge cannot handle is refused (<see cref="ExamplesFileNotMergeableException"/>).
/// </summary>
internal sealed class YamlApiExamplesText : IApiExamplesText
{
    private const string Kind = "APIExamples";
    private const string NewFileHeader = "# Proposed by API Foundry (level 1), review needed.\n";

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

    public string Merged(string? target, string proposal, ValueList<NamedExample> added)
    {
        var proposed = ApiExamplesLayout.Of(proposal);
        return target is null
            ? string.Concat(NewFile(proposed, added))
            : OperationsTextMerge.IntoExisting(ApiExamplesLayout.Of(target), proposed, (operation, name) => added.Contains(new NamedExample(new OperationKey(operation), name)));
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
