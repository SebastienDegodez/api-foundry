using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Who reads the contract an SDK is generated from (EP-007), the one rule of the two queries that serve it: the CI of the SDK
/// repository given for that API, by the token its forge signed, on its default branch alone (<c>SdkRepositoryIdentity.Admits</c>,
/// the identifier and the branch asked of the forge now, so that a repository taken back reads nothing more), as long as it is the
/// repository the first contract was imported for (<c>SdkContractImports.Recognises</c>), so that a repository created again under
/// its name reads nothing, and as long as its pipeline is not revoked; or a member of the owner team of the API, whatever their role in it: they read, they change nothing.
/// An API no team owns has neither (A4.2). Anyone else is refused with <see cref="SdkContractReservedException"/>, whatever the API. A run is never read as a person.
/// </summary>
internal static class SdkContractReaders
{
    /// <summary>Lets the CI of this run read the contract of this SDK; one whose pipeline is revoked is refused as any other, so that it is not told why.</summary>
    public static async Task RequireAsync(PipelineRun run, SdkTarget target, ISdkRepositoryIdentitiesGateway identities, SdkContractImports imports, CancellationToken cancellationToken)
    {
        try
        {
            if (await identities.ServingAsync(target, cancellationToken) is { } identity && identity.Admits(run) && imports.Recognises(target, identity))
            {
                return;
            }
        }
        catch (SdkPipelineRevokedException)
        {
            // Refused below.
        }

        throw new SdkContractReservedException(target.Api);
    }

    /// <summary>Lets the signed-in person read the contract of this SDK.</summary>
    public static async Task RequireAsync(IUserAuthorization authorization, SdkTarget target, ISdkApiOwners owners, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        if (await owners.OwnerTeamOfAsync(target.Api, authorization.TeamSpaces(), cancellationToken) is null)
        {
            throw new SdkContractReservedException(target.Api);
        }
    }
}
