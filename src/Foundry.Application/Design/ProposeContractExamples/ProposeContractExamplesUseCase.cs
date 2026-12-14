using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesCommand"/> for a contract the team brings (an uploaded file, E1.1) under the API
/// ownership rule: refused with <c>ApiOwnedByAnotherTeam</c> when Microcks holds that API and another team owns it
/// (<see cref="IOwnedApis"/>, read through <see cref="IExampleGenerationSources"/>); generated otherwise.
/// </summary>
public sealed class ProposeContractExamplesUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IProposalSubmissions submissions)
{
    public async Task HandleAsync(GenerateExamplesCommand command, CancellationToken cancellationToken)
    {
        await sources.Owned().RequireChangeOfAsync(command.TeamSpaceId, command.Contract, cancellationToken);
        var settings = await sources.SettingsAsync(command.TeamSpaceId, cancellationToken);
        var contract = await sources.ReadAsync(command.Contract, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = await gaps.DesignAsync(
            command.TeamSpaceId,
            ExampleGenerations.DesignerOf(command, sources.Catalog(), settings),
            contract,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            command.AiRegeneration,
            cancellationToken);
        var slug = ApiSlug.Of(contract.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => sources.Writer().WriteAsync(contract.Api, examples, token), slug, design.Examples, cancellationToken);
        await submissions.SubmitAsync(ExampleGenerations.Submission(command, contract, slug, design, dictionaries, files), cancellationToken);
    }
}
