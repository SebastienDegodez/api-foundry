using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="FillExampleGapsCommand"/> (E4.4, E4.5, E1.7): reads the contract of the source under the same ownership
/// rules as the generation that follows (<c>ApiOwnedByAnotherTeam</c>, <c>RepositoryOwnedByAnotherTeam</c>,
/// <c>ImportedApiNotFoundException</c>), designs its examples with the selected techniques, and has the gaps of the design
/// asked of the AI of the team space and the answers kept (<see cref="IExampleGapFilling"/>), then keeps the answers this request
/// resolved under the id of its proposal (<see cref="IKeptGapAnswers"/>). It writes no proposal: the <c>Propose*</c> queries
/// read the answers kept for the proposal, never those of another request. The thin plumbing is duplicated from them.
/// </summary>
public sealed class FillExampleGapsUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IKeptGapAnswers kept)
{
    public async ValueTask HandleAsync(FillExampleGapsCommand command, CancellationToken cancellationToken)
    {
        var generate = new GenerateExamplesQuery(
            command.ProposalId.Value, command.TeamSpaceId, await DocumentOfAsync(command, cancellationToken), command.Techniques);
        var settings = await sources.SettingsAsync(command.TeamSpaceId, cancellationToken);
        var contract = await sources.ReadAsync(generate.Contract, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var answers = await gaps.FillAsync(
            command.TeamSpaceId,
            ExampleGenerations.DesignerOf(generate, sources.Catalog(), settings),
            contract,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            command.AiRegeneration,
            cancellationToken);
        if (answers.Count != 0)
        {
            await kept.KeepAsync(command.ProposalId, answers, cancellationToken);
        }
    }

    private async ValueTask<ContractDocument> DocumentOfAsync(FillExampleGapsCommand command, CancellationToken cancellationToken)
    {
        switch (command.Source)
        {
            case ExampleGapSource.Upload upload:
                await sources.Owned().RequireChangeOfAsync(command.TeamSpaceId, upload.Contract, cancellationToken);
                return upload.Contract;
            case ExampleGapSource.ImportedApi imported:
                (await sources.Owned().OfImportedAsync(imported.Api, cancellationToken)).RequireChangeBy(command.TeamSpaceId, imported.Api);
                return ContractDocument.OfImported(imported.Api, await sources.Microcks().ContractOfAsync(imported.Api, cancellationToken));
            case ExampleGapSource.Repository repository:
                return await RepositoryDocumentAsync(command, repository.Location, cancellationToken);
            default:
                throw new ArgumentOutOfRangeException(nameof(command));
        }
    }

    private async ValueTask<ContractDocument> RepositoryDocumentAsync(FillExampleGapsCommand command, ContractLocation location, CancellationToken cancellationToken)
    {
        var repository = location.Branch.Repository;
        var reaches = (await sources.TeamReads().SettingsOfAsync(command.TeamSpaceId, cancellationToken))
            .Reaches(repository, () => sources.TeamReads().BoundTo(command.TeamSpaceId));
        var contract = ContractDocument.OfRepository(location, reaches ? await sources.Repositories().ContractAtAsync(location, cancellationToken) : null);
        (await sources.Owners().OwnerOfAsync(repository, cancellationToken)).RequireChangeBy(command.TeamSpaceId, repository);
        await sources.Owned().RequireChangeOfAsync(command.TeamSpaceId, contract, cancellationToken);
        return contract;
    }
}
