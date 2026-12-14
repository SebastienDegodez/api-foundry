using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeImportedApiExamplesCommand"/>: only a team the API's owner admits proposes its examples, its
/// own team or any team for a common API (<c>ApiOwnedByAnotherTeam</c> otherwise, API ownership rule); its contract is then
/// read from Microcks and generated from like an uploaded file (E1.1). <c>ImportedApiNotFoundException</c> when Microcks
/// holds no such API.
/// </summary>
public sealed class ProposeImportedApiExamplesUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IProposalSubmissions submissions)
{
    public async Task HandleAsync(ProposeImportedApiExamplesCommand command, CancellationToken cancellationToken)
    {
        (await sources.Owned().OfImportedAsync(command.Api, cancellationToken)).RequireChangeBy(command.TeamSpaceId, command.Api);
        var generate = new GenerateExamplesCommand(
            command.ProposalId, command.TeamSpaceId,
            ContractDocument.OfImported(command.Api, await sources.Microcks().ContractOfAsync(command.Api, cancellationToken)),
            command.Techniques, command.AiRegeneration);
        var settings = await sources.SettingsAsync(generate.TeamSpaceId, cancellationToken);
        var contract = await sources.ReadAsync(generate.Contract, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = await gaps.DesignAsync(
            generate.TeamSpaceId,
            ExampleGenerations.DesignerOf(generate, sources.Catalog(), settings),
            contract,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            generate.AiRegeneration,
            cancellationToken);
        var slug = ApiSlug.Of(contract.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => sources.Writer().WriteAsync(contract.Api, examples, token), slug, design.Examples, cancellationToken);
        await submissions.SubmitAsync(ExampleGenerations.Submission(generate, contract, slug, design, dictionaries, files), cancellationToken);
    }
}
