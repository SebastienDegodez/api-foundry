using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RevokePipelineCommand"/> (EP-007, principle 7): for a person signed in to the web page who manages the API in a team that owns
/// it now, whoever authorised the pipeline, or who administers the instance. The pipeline of an SDK repository is revoked the same way. The forge is not
/// asked: a repository that no longer exists can always be revoked.
/// </summary>
public sealed class RevokePipelineUseCase(
    IPipelineTrustJournalGateway journal, IPipelineSources sources, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RevokePipelineCommand command, CancellationToken cancellationToken)
    {
        var person = PipelineManagers.PersonOf(authorization, signedIn);
        if (!authorization.AdministersTheInstance())
        {
            _ = await PipelineManagers.RequireManagedAsync(sources, authorization, command.Access.Api, cancellationToken);
        }

        // An administrator revokes nothing on a private API they are not told of: it answers as one that does not exist.
        var hidden = await sources.HiddenFromAsync(authorization.TeamSpaces(), cancellationToken);
        var sdks = await sources.SdksAsync(cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held => held.With(sdks).Except(hidden).Revoke(command.Access, new RoleTrace(person, clock.GetUtcNow())), budget.Token);
    }
}
