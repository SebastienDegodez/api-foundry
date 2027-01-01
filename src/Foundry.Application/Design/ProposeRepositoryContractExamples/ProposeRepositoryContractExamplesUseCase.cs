using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeRepositoryContractExamplesQuery"/> (E1.1), answering the draft of the proposal, under the API ownership rule: the contract is read
/// as the team may read it (a repository its settings do not list is refused as absent, see
/// <see cref="ContractDocument.OfRepository"/>), then a repository an administrator bound to another team is refused with
/// <c>RepositoryOwnedByAnotherTeam</c>, whatever the team's own settings list; the contract is then checked against the owner
/// Microcks gives the API (<c>ApiOwnedByAnotherTeam</c>), and the examples are proposed otherwise.
/// </summary>
public sealed class ProposeRepositoryContractExamplesUseCase(IExampleGenerationSources sources, IExampleGapAnswers answers, IUserAuthorization authorization)
{
    public async ValueTask<ProposedExamples> HandleAsync(ProposeRepositoryContractExamplesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireTeamMember(query.TeamSpaceId);
        var contract = await ReachedRepositoryContracts.ChangeableAsync(sources, query.TeamSpaceId, query.Location, cancellationToken);
        var generate = new GenerateExamplesQuery(query.ProposalId, query.TeamSpaceId, contract, query.Techniques);
        var read = await sources.ExampleContractAsync(generate.Contract, cancellationToken);
        authorization.RequireChange(query.TeamSpaceId, read.Api.Name);
        var settings = await sources.SettingsAsync(generate.TeamSpaceId, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = await answers.DesignAsync(
            new ProposalId(generate.ProposalId),
            ExampleGenerations.DesignerOf(generate, read, sources.Catalog(), settings),
            read,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            cancellationToken);
        var slug = ApiSlug.Of(read.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => sources.Writer().WriteAsync(read.Api, examples, token), slug, design.Examples, cancellationToken);
        var dispatchers = await ExampleGenerations.DispatchersAsync(sources.MetadataWriter(), read, design.Examples, cancellationToken);
        return ExampleGenerations.Submission(generate, read, slug, design, dictionaries, settings.Disabled, [.. files, .. dispatchers]);
    }
}
