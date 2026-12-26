using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the pipelines trusted with the contract of every API (EP-007), the SDK repositories given to Foundry included, for an administrator of the
/// instance signed in to the web page. Those of a private API of another team are left out: it is never named to them (A5.2).
/// </summary>
public sealed class ListTrustedPipelinesUseCase(IPipelineTrustJournalGateway journal, IPipelineSources sources, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public async Task<TrustedPipelinesViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        _ = ForgeAdministrator.Of(authorization, signedIn);
        var hidden = await sources.HiddenFromAsync(authorization.TeamSpaces(), cancellationToken);
        var held = (await journal.ReadAsync(cancellationToken)).With(await sources.SdksAsync(cancellationToken)).Except(hidden);
        return await TrustedPipelinesViewModel.OfAsync(held, sources, true, cancellationToken);
    }
}
