using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesQuery"/>, answering the draft of the proposal, for a contract the team brings (an uploaded file, E1.1) under the API
/// ownership rule: refused with <c>ApiOwnedByAnotherTeam</c> when Microcks holds that API and another team owns it
/// (<see cref="IOwnedApis"/>, read through <see cref="IExampleGenerationSources"/>); generated otherwise.
/// </summary>
public sealed class ProposeContractExamplesUseCase(IExampleGenerationSources sources, IExampleGapAnswers answers, IUserAuthorization authorization)
{
    public async ValueTask<ProposedExamples> HandleAsync(GenerateExamplesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpaceId);
        await sources.Owned().RequireChangeOfAsync(query.TeamSpaceId, query.Contract, cancellationToken);
        var contract = await sources.ExampleContractAsync(query.Contract, cancellationToken);
        authorization.RequireChange(query.TeamSpaceId, contract.Api.Name);
        var settings = await sources.SettingsAsync(query.TeamSpaceId, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = await answers.DesignAsync(
            new ProposalId(query.ProposalId),
            ExampleGenerations.DesignerOf(query, contract, sources.Catalog(), settings),
            contract,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            cancellationToken);
        var slug = ApiSlug.Of(contract.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => sources.Writer().WriteAsync(contract.Api, examples, token), slug, design.Examples, cancellationToken);
        var dispatchers = await ExampleGenerations.DispatchersAsync(sources.MetadataWriter(), contract, design.Examples, cancellationToken);
        return ExampleGenerations.Submission(query, contract, slug, design, dictionaries, settings.Disabled, [.. files, .. dispatchers]);
    }
}
