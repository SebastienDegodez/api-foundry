#pragma warning disable CS9113, CA1822
using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="WithdrawForgeOrganisationCommand"/> (EP-007).</summary>
public sealed class WithdrawForgeOrganisationUseCase(IForgeTrustJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public Task HandleAsync(WithdrawForgeOrganisationCommand command, CancellationToken cancellationToken) => Task.CompletedTask;
}
