using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceLinks"/>: the links a team space declares, read again on every call from its
/// <c>.foundry/dictionaries/links.yaml</c> (E3.4): at most <see cref="MostLinks"/> entries, each with at most
/// <see cref="MostParameters"/> parameters and an operation, a target, a name and an expression of at most
/// <see cref="LongestText"/> characters; an entry missing its operation, its target or its parameters, or over these bounds,
/// is skipped alone. No entry point: the downstream adapter of Design calls it through the interface.
/// </summary>
public sealed class TeamSpaceLinks(ITeamLinkFilesGateway files) : ITeamSpaceLinks
{
    internal const int MostLinks = 200;
    internal const int MostParameters = 20;
    internal const int LongestText = 300;

    public TeamLinks Links(TeamSpaceId teamSpaceId) => Published(files.Links(teamSpaceId));

    public async ValueTask<TeamLinks> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Published(await files.LinksAsync(teamSpaceId, cancellationToken));

    private static TeamLinks Published(IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> declared) =>
        new(declared.Take(MostLinks).Where(Readable).Select(View).ToValueList());

    private static bool Readable(ITeamLinkFilesGateway.DeclaredLink link) =>
        link.Parameters is { Count: > 0 and <= MostParameters } parameters
        && new[] { link.Operation, link.Target }
            .Concat(parameters.SelectMany(entry => new[] { entry.Key, entry.Value }))
            .All(Written);

    private static bool Written(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= LongestText;

    private static TeamLinks.TeamLinkView View(ITeamLinkFilesGateway.DeclaredLink link) =>
        new(
            link.Operation!.Trim(),
            link.Target!.Trim(),
            link.Parameters!.Select(entry => new TeamLinks.ParameterView(entry.Key.Trim(), entry.Value!.Trim())).ToValueList());
}
