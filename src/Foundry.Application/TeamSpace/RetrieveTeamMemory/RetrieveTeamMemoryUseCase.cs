using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.TeamSpace.TeamMemoryOverviewViewModel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RetrieveTeamMemoryQuery"/> (E4.2): the values the team space's memory proposes for promotion, at most
/// <see cref="Shown"/>, and its promoted files, read again from <c>.foundry/memory/</c>. Only the caller's team space is
/// read (§11 Isolation).
/// </summary>
public sealed class RetrieveTeamMemoryUseCase(IMemoryJournalGateway journal, ITeamFolderGateway folder)
{
    internal const int Shown = 50;

    public TeamMemoryOverviewViewModel Handle(RetrieveTeamMemoryQuery query)
    {
        var promoted = new MemoryFiles(folder.ReadMemory(query.TeamSpaceId).ToValueList());
        return new TeamMemoryOverviewViewModel(
            journal.Memory(query.TeamSpaceId).Proposals(promoted).Take(Shown)
                .Select(proposal => new ProposedValue(proposal.Value.Field.Name, proposal.Value.Value.Text, proposal.Confirmations.Count))
                .ToValueList(),
            promoted.Files.Select(File).ToValueList(),
            Confirmations.Threshold().Count);
    }

    private static PromotedFile File(TeamDictionary file) => new(file.Name.Value, file.Field, file.Values.Count);
}
