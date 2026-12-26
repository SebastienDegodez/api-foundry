using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Lists the organisations Foundry trusts, each with the address of its issuer, and the decisions about them (EP-007), for an administrator of
/// the instance signed in to the web page.
/// </summary>
public sealed class ListTrustedForgesUseCase(IForgeTrustJournalGateway journal, IForgeIssuersGateway issuers, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public async Task<TrustedForgesViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        _ = ForgeAdministrator.Of(authorization, signedIn);
        var held = await journal.ReadAsync(cancellationToken);
        return new(
            [.. held.InForce().Select(declaration => TrustedForgeViewModel.Of(declaration, issuers.AddressOf(declaration.Change.Organisation.Id)))],
            [.. held.Journal().Select(ForgeTrustDecisionViewModel.Of)]);
    }
}
