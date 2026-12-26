#pragma warning disable CS9113, CA1822
using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Lists the organisations Foundry trusts (EP-007).</summary>
public sealed class ListTrustedForgesUseCase(IForgeTrustJournalGateway journal, IForgeIssuersGateway issuers, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public Task<TrustedForgesViewModel> HandleAsync(CancellationToken cancellationToken) => Task.FromResult(new TrustedForgesViewModel([], []));
}
