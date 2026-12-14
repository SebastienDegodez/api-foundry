using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeRepositoryContractExamplesCommand"/> (E1.1) under the API ownership rule: the contract is read
/// as the team may read it (a repository its settings do not list is refused as absent, see
/// <see cref="ContractDocument.OfRepository"/>), then a repository an administrator bound to another team is refused with
/// <c>RepositoryOwnedByAnotherTeam</c>, whatever the team's own settings list; the contract is then checked against the owner
/// Microcks gives the API (<c>ApiOwnedByAnotherTeam</c>), and the examples are proposed otherwise.
/// </summary>
public sealed class ProposeRepositoryContractExamplesUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IProposalSubmissions submissions)
{
    public async Task HandleAsync(ProposeRepositoryContractExamplesCommand command, CancellationToken cancellationToken)
    {
        var repository = command.Location.Branch.Repository;
        var reaches = (await sources.TeamReads().SettingsOfAsync(command.TeamSpaceId, cancellationToken))
            .Reaches(repository, () => sources.TeamReads().BoundTo(command.TeamSpaceId));
        var contract = ContractDocument.OfRepository(command.Location, reaches ? await sources.Repositories().ContractAtAsync(command.Location, cancellationToken) : null);
        (await sources.Owners().OwnerOfAsync(repository, cancellationToken)).RequireChangeBy(command.TeamSpaceId, repository);
        await sources.Owned().RequireChangeOfAsync(command.TeamSpaceId, contract, cancellationToken);
        var generate = new GenerateExamplesCommand(command.ProposalId, command.TeamSpaceId, contract, command.Techniques, command.AiRegeneration);
        var settings = await sources.SettingsAsync(generate.TeamSpaceId, cancellationToken);
        var read = await sources.ReadAsync(generate.Contract, cancellationToken);
        var draws = sources.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = await gaps.DesignAsync(
            generate.TeamSpaceId,
            ExampleGenerations.DesignerOf(generate, sources.Catalog(), settings),
            read,
            ExampleGenerations.ResolutionOf(settings, dictionaries, draws),
            generate.AiRegeneration,
            cancellationToken);
        var slug = ApiSlug.Of(read.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => sources.Writer().WriteAsync(read.Api, examples, token), slug, design.Examples, cancellationToken);
        await submissions.SubmitAsync(ExampleGenerations.Submission(generate, read, slug, design, dictionaries, files), cancellationToken);
    }
}
