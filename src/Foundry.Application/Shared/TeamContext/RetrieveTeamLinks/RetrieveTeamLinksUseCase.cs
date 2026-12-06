using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RetrieveTeamLinksQuery"/> from the team space's own <c>.foundry/dictionaries/links.yaml</c>, read
/// again on every call (E3.4): at most <see cref="MostLinks"/> entries, each with at most <see cref="MostParameters"/>
/// parameters and an operation, a target, a name and an expression of at most <see cref="LongestText"/> characters; an
/// entry missing its operation, its target or its parameters, or over these bounds, is skipped alone.
/// </summary>
public sealed class RetrieveTeamLinksUseCase(ITeamLinkFilesGateway files)
{
    internal const int MostLinks = 200;
    internal const int MostParameters = 20;
    internal const int LongestText = 300;

    public TeamLinks Retrieve(RetrieveTeamLinksQuery query) =>
        new(files.Links(query.TeamSpaceId).Take(MostLinks).Where(Readable).Select(View).ToValueList());

    private static bool Readable(ITeamLinkFilesGateway.DeclaredLink link) =>
        link.Parameters is { Count: > 0 and <= MostParameters } parameters
        && new[] { link.Operation, link.Target }
            .Concat(parameters.SelectMany(entry => new[] { entry.Key, entry.Value }))
            .All(Written);

    private static bool Written(string? text) => text is not null && !string.IsNullOrWhiteSpace(text) && text.Length <= LongestText;

    private static TeamLinks.TeamLinkView View(ITeamLinkFilesGateway.DeclaredLink link) =>
        new(
            link.Operation!.Trim(),
            link.Target!.Trim(),
            link.Parameters!.Select(entry => new TeamLinks.ParameterView(entry.Key.Trim(), entry.Value!.Trim())).ToValueList());
}
