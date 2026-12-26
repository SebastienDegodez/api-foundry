using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The audits kept for a team space, but those of an API no team owns (A4.2), as the catalogue tells it: Microcks, which names the
/// owner of the others, may not answer. They stay in <paramref name="audits"/>, and are read again once a team owns the API.
/// </summary>
internal sealed class AuditsOfOwnedApis(IContractAuditsGateway audits, IUnownedApis unowned) : IContractAuditsGateway
{
    public ValueTask ReplaceAsync(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken) =>
        audits.ReplaceAsync(teamSpaceId, source, readFrom, audited, cancellationToken);

    public async ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var without = await unowned.UnownedAsync(cancellationToken).ConfigureAwait(false);
        var kept = await audits.KeptAsync(teamSpaceId, cancellationToken).ConfigureAwait(false);
        return kept with { Audits = [.. kept.Audits.Where(audited => !without.Contains(audited.Audit.Contract.Api.Name))] };
    }
}
