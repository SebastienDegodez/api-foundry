using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the links each team space declares in <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/dictionaries/links.yaml</c>
/// (E3.4), read again at each call: a list <c>links</c>, each entry an <c>operation</c>, a <c>target</c> and a map
/// <c>parameters</c> of runtime expressions, in file order. Anti-Corruption Layer: no YAML or file-system type leaves it.
/// A file that <see cref="DeclarationFiles"/> does not read reads as no link; a value that is not a text reads as empty,
/// so that its entry is skipped alone by the use case. Never fails the composition it serves.
/// </summary>
public sealed class FileSystemTeamLinks(string directory) : ITeamLinkFilesGateway
{
    private const string LinksFile = "links.yaml";

    private readonly DeclarationFiles files = new(directory);

    public IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> Links(TeamSpaceId teamSpaceId) =>
        [.. files.Read(teamSpaceId, LinksFile).Field("links").Elements().Select(Link)];

    /// <summary>The async twin of <see cref="Links"/>: the same entries, the file read without blocking.</summary>
    public async ValueTask<IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink>> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await files.ReadAsync(teamSpaceId, LinksFile, cancellationToken)).Field("links").Elements().Select(Link)];

    private static ITeamLinkFilesGateway.DeclaredLink Link(YamlNode entry)
    {
        var parameters = new OrderedDictionary<string, string?>(StringComparer.Ordinal);
        if (entry.Field("parameters") is YamlMappingNode written)
        {
            foreach (var (name, value) in written.Children)
            {
                parameters[DeclarationFiles.Text(name)] = DeclarationFiles.Text(value);
            }
        }

        return new(DeclarationFiles.Text(entry.Field("operation")), DeclarationFiles.Text(entry.Field("target")), parameters);
    }
}
