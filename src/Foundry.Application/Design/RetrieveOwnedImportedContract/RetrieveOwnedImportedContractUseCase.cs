using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: the contract of an API Microcks has imported, as a person of the company reads it (E1.1), whatever team owns it; refused
/// with <see cref="ApiWithoutOwnerException"/> while no team does (A4.2) and with <see cref="ImportedApiNotFoundException"/> when
/// Microcks holds no such API, or when it is private to a team the person is not of (A5.3). The command line, which reads a Microcks by itself, goes through <see cref="RetrieveImportedContractUseCase"/>.
/// </summary>
public sealed class RetrieveOwnedImportedContractUseCase(IOwnedApis ownership, IMicrocksContractsGateway microcks, IHiddenApis hidden, IUserAuthorization user)
{
    public async ValueTask<ContractDocument> RetrieveAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var owner = await ownership.OfImportedAsync(api, cancellationToken);
        var teams = user.TeamSpaces();
        (await hidden.HiddenFromAsync(teams, cancellationToken)).RequireSeen(api, owner, teams);
        owner.RequireOneOf(api.Name);
        return ContractDocument.OfImported(api, await microcks.ExampleContractOfAsync(api, cancellationToken));
    }
}
