using Foundry.Application.Shared;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="FillExampleGapsCommand"/> (E4.4, E4.5, E1.7): reads the contract of the source under the same ownership
/// rules as the generation that follows (<c>ApiOwnedByAnotherTeam</c>, <c>RepositoryOwnedByAnotherTeam</c>,
/// <c>ImportedApiNotFoundException</c>, also for an API private to another team, A5.3), designs its examples with the selected techniques, and has the gaps of the design
/// asked of the AI of the team space and the answers kept (<see cref="IExampleGapFilling"/>), then keeps the answers this request
/// resolved under the id of its proposal (<see cref="IKeptGapAnswers"/>). It writes no proposal: the <c>Propose*</c> queries
/// read the answers kept for the proposal, never those of another request. No AI is asked for the messages of an API of events (E1.11). The thin plumbing is duplicated from them.
/// </summary>
public sealed class FillExampleGapsUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IKeptGapAnswers kept, IHiddenApis hidden, IUserAuthorization authorization)
{
    public async ValueTask HandleAsync(FillExampleGapsCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(command.TeamSpaceId);
        var generate = new GenerateExamplesQuery(
            command.ProposalId.Value, command.TeamSpaceId, await DocumentOfAsync(command, cancellationToken), command.Techniques);
        var contract = await sources.ExampleContractAsync(generate.Contract, cancellationToken);
        authorization.RequireChange(command.TeamSpaceId, contract.Api.Name);
        if (contract.Kind == ContractKind.Events)
        {
            return;
        }

        var settings = await sources.SettingsAsync(command.TeamSpaceId, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var answers = await gaps.FillAsync(
            command.TeamSpaceId,
            ExampleGenerations.DesignerOf(generate, contract, sources.Catalog(), settings),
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
                var owner = await sources.Owned().OfImportedAsync(imported.Api, cancellationToken);
                var teams = authorization.TeamSpaces();
                (await hidden.HiddenFromAsync(teams, cancellationToken)).RequireSeen(imported.Api, owner, teams);
                owner.RequireChangeBy(command.TeamSpaceId, imported.Api);
                return ContractDocument.OfImported(imported.Api, await sources.Microcks().ExampleContractOfAsync(imported.Api, cancellationToken));
            case ExampleGapSource.Repository repository:
                return await ReachedRepositoryContracts.ChangeableAsync(sources, command.TeamSpaceId, repository.Location, cancellationToken);
            default:
                throw new ArgumentOutOfRangeException(nameof(command));
        }
    }
}
