using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="IdentifyPipelineIssuerQuery"/> (EP-007, principle 7), asked at every call of a pipeline of Azure DevOps before anything of its
/// token is believed: the organisation an administrator declared, and did not withdraw, whose issuer this is. The journal is read again each time, so
/// that a withdrawal counts at the next call on every replica. The addresses compared are the ones Foundry makes itself: the one of the token leads
/// nowhere. An issuer of no organisation declared is refused with <see cref="PipelineIssuerNotTrustedException"/>.
/// </summary>
public sealed class IdentifyPipelineIssuerUseCase(IForgeTrustJournalGateway journal, IForgeIssuersGateway issuers)
{
    public async Task<ForgeOrganisationId> HandleAsync(IdentifyPipelineIssuerQuery query, CancellationToken cancellationToken)
    {
        var held = await journal.ReadAsync(cancellationToken);
        return held.Journal().Select(decision => decision.Change.Organisation.Id).FirstOrDefault(organisation => issuers.AddressOf(organisation).Length > 0)
            ?? throw new PipelineIssuerNotTrustedException();
    }
}
