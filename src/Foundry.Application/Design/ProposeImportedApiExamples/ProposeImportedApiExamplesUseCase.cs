using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeImportedApiExamplesCommand"/>: only a team the API's owner admits proposes its examples, its
/// own team or any team for a common API (<c>ApiOwnedByAnotherTeam</c> otherwise, API ownership rule); its contract is then
/// read from Microcks and generated from like an uploaded file (E1.1). <c>ImportedApiNotFoundException</c> when Microcks
/// holds no such API.
/// </summary>
public sealed class ProposeImportedApiExamplesUseCase(
    IOwnedApis ownership,
    IMicrocksContractsGateway microcks,
    GenerateExamplesUseCase generateExamples)
{
    public void Handle(ProposeImportedApiExamplesCommand command)
    {
        ownership.OfImported(command.Api).RequireChangeBy(command.TeamSpaceId, command.Api);
        generateExamples.Generate(new GenerateExamplesCommand(
            command.ProposalId, command.TeamSpaceId,
            ContractDocument.OfImported(command.Api, microcks.ContractOf(command.Api)),
            command.Techniques, command.AiRegeneration));
    }
}
