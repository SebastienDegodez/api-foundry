using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the transitions each team space declares in
/// <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/dictionaries/transitions.yaml</c> (E3.5, §14), read again at each call: a
/// list <c>transitions</c>, each entry a <c>field</c>, a <c>from</c> and a <c>to</c> state, in file order. Anti-Corruption
/// Layer: no YAML or file-system type leaves it. A file that <see cref="DeclarationFiles"/> does not read reads as no
/// transition; a value that is not a text reads as empty, so that its entry is skipped alone by the use case. Never fails
/// the composition or the coverage it serves.
/// </summary>
public sealed class FileSystemTeamTransitions(string directory) : ITeamTransitionFilesGateway
{
    private const string TransitionsFile = "transitions.yaml";

    private readonly DeclarationFiles files = new(directory);

    public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpaceId) =>
        [.. files.Read(teamSpaceId, TransitionsFile).Field("transitions").Elements().Select(Transition)];

    /// <summary>The async twin of <see cref="Transitions"/>: the same entries, the file read without blocking.</summary>
    public async ValueTask<IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition>> TransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await files.ReadAsync(teamSpaceId, TransitionsFile, cancellationToken)).Field("transitions").Elements().Select(Transition)];

    private static ITeamTransitionFilesGateway.DeclaredTransition Transition(YamlNode entry) =>
        new(DeclarationFiles.Text(entry.Field("field")), DeclarationFiles.Text(entry.Field("from")), DeclarationFiles.Text(entry.Field("to")));
}
