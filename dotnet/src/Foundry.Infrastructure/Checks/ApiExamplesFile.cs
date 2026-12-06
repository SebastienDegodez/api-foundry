using System.Text.Json.Nodes;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// A proposed APIExamples file (<c>*.examples.yaml</c>, <c>*.ai-examples.yaml</c> or their <c>.yml</c> spelling, PRD §10) with
/// its YAML mapping, or why it has none: no text, a root that is no mapping, a key written twice, no YAML.
/// </summary>
internal sealed record ApiExamplesFile(ProposedFile File, JsonObject? Tree, string? Unreadable)
{
    private static readonly string[] Suffixes = [".examples.yaml", ".examples.yml", ".ai-examples.yaml", ".ai-examples.yml"];

    internal string Path => File.Path;

    /// <summary>Whether the path names an APIExamples file.</summary>
    internal static bool IsApiExamples(ProposedFile file) =>
        Suffixes.Any(suffix => file.Path.EndsWith(suffix, StringComparison.Ordinal));

    internal static IReadOnlyList<ApiExamplesFile> Of(ProposedFiles files) =>
        [.. files.Where(IsApiExamples).Select(Read)];

    /// <summary>The operation keys (<c>VERB /path</c>), in file order.</summary>
    internal IReadOnlyList<string> OperationKeys() =>
        Tree?["operations"] is JsonObject operations ? [.. operations.Select(operation => operation.Key)] : [];

    private static ApiExamplesFile Read(ProposedFile file)
    {
        var document = YamlDocument.Read(file.Content);
        return document switch
        {
            { Unreadable: not null } => new ApiExamplesFile(file, null, document.Unreadable),
            { Tree: null } => new ApiExamplesFile(file, null, "the file is empty"),
            { Tree: JsonObject root } => new ApiExamplesFile(file, root, null),
            _ => new ApiExamplesFile(file, null, "the root is not a mapping"),
        };
    }
}
