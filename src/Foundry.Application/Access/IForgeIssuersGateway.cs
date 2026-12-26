using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: who signs the tokens of the pipelines of an organisation of Azure DevOps (EP-007). The address is the adapter's, made of the
/// identifier and of a setting: never read from a person nor from a token.
/// </summary>
public interface IForgeIssuersGateway
{
    /// <summary>The address of the issuer of this organisation, which its tokens name.</summary>
    string AddressOf(ForgeOrganisationId organisation);

    /// <summary>
    /// Reads what the issuer of this organisation publishes, its keys included. Refused with <see cref="ForgeOrganisationNotFoundException"/>
    /// when nothing is published there, with <see cref="ForgeIssuerMismatchException"/> when what is there is not this issuer, and with
    /// <see cref="ForgeIssuerUnreachableException"/> when no answer tells whether the organisation exists.
    /// </summary>
    Task RequireAsync(ForgeOrganisationId organisation, CancellationToken cancellationToken);
}
