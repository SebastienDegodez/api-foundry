using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.TeamSpace.TeamMemoryOverviewViewModel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RetrieveTeamMemoryQuery"/> (E4.2): the values the team space's memory proposes for promotion, at most
/// <see cref="Shown"/>, and its promoted files, read again from <c>.foundry/memory/</c>. Only the caller's team space is
/// read (§11 Isolation).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveTeamMemoryUseCase(IKeptMemoryGateway journal, ITeamFolderGateway folder, IUserAuthorization user)
{
    internal const int Shown = 50;

    public async Task<TeamMemoryOverviewViewModel> HandleAsync(RetrieveTeamMemoryQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var promoted = new MemoryFiles((await folder.ReadMemoryAsync(query.TeamSpaceId, cancellationToken)).ToValueList());
        return new TeamMemoryOverviewViewModel(
            (await journal.MemoryAsync(query.TeamSpaceId, cancellationToken)).Proposals(promoted).Take(Shown)
                .Select(proposal => new ProposedValue(proposal.Value.Field.Name, proposal.Value.Value.Text, proposal.Confirmations.Count))
                .ToValueList(),
            promoted.Files.Select(File).ToValueList(),
            Confirmations.Threshold().Count);
    }

    private static PromotedFile File(TeamDictionary file) => new(file.Name.Value, file.Field, file.Values.Count);
}
