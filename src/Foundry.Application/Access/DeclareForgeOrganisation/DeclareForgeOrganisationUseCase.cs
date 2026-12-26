#pragma warning disable CS9113, CA1822
using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="DeclareForgeOrganisationCommand"/> (EP-007).</summary>
public sealed class DeclareForgeOrganisationUseCase(
    IForgeTrustJournalGateway journal, IForgeIssuersGateway issuers, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public Task HandleAsync(DeclareForgeOrganisationCommand command, CancellationToken cancellationToken) => Task.CompletedTask;
}
