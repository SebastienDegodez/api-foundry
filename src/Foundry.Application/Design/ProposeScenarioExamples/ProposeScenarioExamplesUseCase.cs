using Foundry.Application.Shared;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesFromScenariosQuery"/> (E1.3), answering the draft of the proposal, under the bounds of the feature files
/// (<see cref="ScenarioFileBounds"/>, checked first) and the API ownership rule: refused with
/// <c>ApiOwnedByAnotherTeam</c> when Microcks holds the API of the contract and another team owns it
/// (<see cref="IOwnedApis"/>, read through <see cref="IScenarioExampleSources"/>); generated otherwise.
/// </summary>
public sealed class ProposeScenarioExamplesUseCase(IScenarioExampleSources sources, IUserAuthorization authorization)
{
    public async ValueTask<ProposedExamples> HandleAsync(GenerateExamplesFromScenariosQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpaceId);
        ScenarioFileBounds.Bounded(query.Features);
        await sources.Owned().RequireChangeOfAsync(query.TeamSpaceId, query.Contract, cancellationToken);
        var contract = await sources.ReadAsync(query.Contract, cancellationToken);
        authorization.RequireChange(query.TeamSpaceId, contract.Api.Name);
        var settings = await sources.SettingsAsync(query.TeamSpaceId, cancellationToken);
        var api = contract.Api;
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var mappings = await sources.MappingsAsync(query.TeamSpaceId, cancellationToken);
        var scenarios = new List<Scenario>();
        foreach (var feature in query.Features)
        {
            scenarios.AddRange(await sources.ReadAsync(feature, cancellationToken));
        }
        var coverage = ScenarioLinker.Link([.. scenarios], mappings, contract.OperationKeys());
        var examples = ScenarioExampleDesigner.Design(
            contract,
            coverage,
            ValueResolution.Of(settings.Seed, settings.Examples, ValueLanguage.Of(settings.Language), draws)
                .With(dictionaries)
                .With(TeamDictionaryDrafts.Memory(settings, draws)));
        var slug = ApiSlug.Of(api);
        var file = new SubmittedFile(new ExamplesFileName(slug).Path(), await sources.Writer().WriteAsync(api, examples.Valid(), cancellationToken));
        return new ProposedExamples(
                query.ProposalId,
                query.TeamSpaceId,
                api.Name.Value,
                api.Version.Value,
                slug.Value,
                [file],
                [.. examples.Stream().Select(ExampleDrafts.Draft)],
                [],
                [],
                [.. TeamDictionaryDrafts.UnusedIn(dictionaries, contract).Concat(ScenarioExampleGenerations.Untraced(coverage, examples))],
                new SubmittedFile(query.Contract.Name, query.Contract.Content));
    }
}
