using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="AuthorisePipelineCommand"/> (EP-007, principle 7): for a person signed in to the web page who manages the API in a team that
/// owns it, or who administers the instance. The repository must be bound to that same team: the forge is asked nothing before, so that nobody learns
/// here which repositories Foundry reads. It is then read as Foundry's application, and known from now on by the identifiers its forge answers. The
/// forge is asked while the journal is free, so the pipeline is admitted, and the decision dated, when it is kept.
/// </summary>
public sealed class AuthorisePipelineUseCase(
    IPipelineTrustJournalGateway journal, IPipelineSources sources, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AuthorisePipelineCommand command, CancellationToken cancellationToken)
    {
        var person = PipelineManagers.PersonOf(authorization, signedIn);
        var repository = command.Access.Repository;
        var space = await SpaceOfAsync(command.Access, cancellationToken) ?? throw new PipelineRepositoryNotBoundException(repository);
        var known = await sources.FindAsync(repository, cancellationToken) ?? throw new PipelineRepositoryNotReadableException(repository);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held => held.Authorise(command.Access, new PipelineGrant(known.Id, space), new RoleTrace(person, clock.GetUtcNow())), budget.Token);
    }

    /// <summary>
    /// The team space that owns the API and has the repository; none otherwise. An administrator of the instance is told of no private API of another
    /// team: it then has no owner, as one that does not exist.
    /// </summary>
    private async Task<TeamSpaceId?> SpaceOfAsync(PipelineAccess access, CancellationToken cancellationToken)
    {
        var (api, repository) = access;
        if (!authorization.AdministersTheInstance())
        {
            var managed = await PipelineManagers.RequireManagedAsync(sources, authorization, api, cancellationToken);
            return FirstOf(managed.Intersect(await HoldersOfAsync(repository, cancellationToken)));
        }

        if ((await sources.HiddenFromAsync(authorization.TeamSpaces(), cancellationToken)).Contains(api))
        {
            return null;
        }

        return FirstOf(await PipelineManagers.OwnersAmongAsync(sources, await HoldersOfAsync(repository, cancellationToken), api, cancellationToken));
    }

    private static TeamSpaceId? FirstOf(IEnumerable<TeamSpaceId> spaces) => spaces.FirstOrDefault();

    /// <summary>The team spaces this repository is bound to; none for one of no team, which is nobody's here.</summary>
    private async Task<IReadOnlyList<TeamSpaceId>> HoldersOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        (await sources.OwnersOfAsync([repository], cancellationToken))[repository].Teams;
}
