using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeImportedApiExamplesQuery"/>, answering the draft of the proposal: only a team the API's owner admits proposes its examples, its
/// own team (<c>ApiOwnedByAnotherTeam</c> otherwise, <c>ApiWithoutOwner</c> when no team owns it, API ownership rule); its contract is then
/// read from Microcks and generated from like an uploaded file (E1.1). <c>ImportedApiNotFoundException</c> when Microcks
/// holds no such API, or when it is private to a team the person is not of (A5.3).
/// </summary>
public sealed class ProposeImportedApiExamplesUseCase(IExampleGenerationSources sources, IExampleGapAnswers answers, IHiddenApis hidden, IUserAuthorization authorization)
{
    public async ValueTask<ProposedExamples> HandleAsync(ProposeImportedApiExamplesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpaceId);
        var owner = await sources.Owned().OfImportedAsync(query.Api, cancellationToken);
        var teams = authorization.TeamSpaces();
        (await hidden.HiddenFromAsync(teams, cancellationToken)).RequireSeen(query.Api, owner, teams);
        owner.RequireChangeBy(query.TeamSpaceId, query.Api);
        var generate = new GenerateExamplesQuery(
            query.ProposalId, query.TeamSpaceId,
            ContractDocument.OfImported(query.Api, await sources.Microcks().ExampleContractOfAsync(query.Api, cancellationToken)),
            query.Techniques);
        var contract = await sources.ExampleContractAsync(generate.Contract, cancellationToken);
        authorization.RequireChange(query.TeamSpaceId, contract.Api.Name);
        var settings = await sources.SettingsAsync(generate.TeamSpaceId, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = await answers.DesignAsync(
            new ProposalId(generate.ProposalId),
            ExampleGenerations.DesignerOf(generate, contract, sources.Catalog(), settings),
            contract,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            cancellationToken);
        var slug = ApiSlug.Of(contract.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => sources.Writer().WriteAsync(contract.Api, examples, token), slug, design.Examples, cancellationToken);
        var dispatchers = await ExampleGenerations.DispatchersAsync(sources.MetadataWriter(), contract, design.Examples, cancellationToken);
        return ExampleGenerations.Submission(generate, contract, slug, design, dictionaries, settings.Disabled, [.. files, .. dispatchers]);
    }
}
