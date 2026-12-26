using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the keys that sign the tokens of the pipelines of an organisation of Azure DevOps (EP-007), read from its issuer now. Asked for an organisation
/// an administrator declared and nothing else, as the address is made of its identifier.
/// </summary>
public interface IForgeKeysGateway
{
    /// <summary>The keys, as the issuer publishes them (a JSON Web Key Set). Refused as <see cref="IForgeIssuersGateway.RequireAsync"/> is.</summary>
    Task<string> KeysOfAsync(ForgeOrganisationId organisation, CancellationToken cancellationToken);
}
