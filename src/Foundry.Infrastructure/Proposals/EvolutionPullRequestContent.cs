using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Proposal's <see cref="IEvolutionPullRequestContent"/>: forwards to the contracts of the team space and to the words of the message files. It decides nothing.</summary>
internal sealed class EvolutionPullRequestContent(IContractsOfTeamSpace contracts, IContractEvolutionWording wording) : IEvolutionPullRequestContent
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => contracts.OwnedByAsync(space, cancellationToken);

    public Task<EvolvedContractFile?> FileOfAsync(TeamSpaceId space, ApiIdentity api, CancellationToken cancellationToken) => contracts.FileOfAsync(space, api, cancellationToken);

    public string Title(Language language, EvolutionSubject subject) => wording.Title(language, subject);

    public string Body(Language language, EvolutionFile evolution, Reviewer accepted, ProposedCompatibility compatibility) => wording.Body(language, evolution, accepted, compatibility);
}
