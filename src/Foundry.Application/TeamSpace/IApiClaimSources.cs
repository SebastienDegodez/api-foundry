using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: what a claim on an API reads beside its journal (A4.4): the person at the web page, the team spaces, the APIs of the catalogue and
/// the partner companies they are open to. Read-only: the use cases and the domain decide.
/// </summary>
public interface IApiClaimSources
{
    /// <summary>The name of the person signed in to the web page; none for anything else (<see cref="Shared.IPersonAtTheWebPage"/>).</summary>
    string? Person();

    /// <summary>Whether Foundry knows this team space.</summary>
    Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>Every API with a contract, with its owner of now; never asked while a claim is being validated (<see cref="Shared.IApiProvenances"/>).</summary>
    Task<ApiProvenances> ApisAsync(CancellationToken cancellationToken);

    /// <summary>The companies this API is open to at this very moment, by name.</summary>
    Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken);
}
