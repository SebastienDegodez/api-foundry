using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Gateway: « Which links does this team space declare between its operations? » (E3.4) The entries of its
/// <c>.foundry/dictionaries/links.yaml</c>, in file order; none when the file is missing, too large, outside the team
/// space's folder or unreadable.
/// </summary>
public interface ITeamLinkFilesGateway
{
    IReadOnlyList<DeclaredLink> Links(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Links"/>: the same entries, read without blocking.</summary>
    ValueTask<IReadOnlyList<DeclaredLink>> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>One entry as written: the operation, the target and each parameter's runtime expression, in file order.</summary>
    sealed record DeclaredLink(string? Operation, string? Target, IReadOnlyDictionary<string, string?>? Parameters);
}
