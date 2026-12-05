using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Languages;

/// <summary>
/// Generates the examples of a contract for a team space with its seed (E1.7) and submits them as a proposal, one review
/// item per operation. No language is an input: artefacts are never translated (E1.21).
/// </summary>
public sealed class GenerateExamplesUseCase(ISeeds seeds, IContractReader contracts, IExamplesWriter writer, IProposals proposals)
{
    public void Generate(ProposalId proposalId, TeamSpaceId teamSpaceId, string contractName)
    {
        var seed = seeds.SeedOf(teamSpaceId);
        var contract = contracts.Read(contractName);
        var path = new ExamplesFileName(ApiSlug.Of(contract.Api)).Path();
        var file = new ProposedFile(path, writer.Write(contract.Api, contract.Operations, seed));
        proposals.Save(proposalId, teamSpaceId, Proposal.Submit([file], contract.Operations));
    }
}
