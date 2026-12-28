using Foundry.Application.Shared;

namespace Foundry.Application.TeamSpace;

/// <summary>Reads whether another team may validate a claim, and who decided it (A4.7), for an administrator of the instance alone.</summary>
public sealed class ReadOtherTeamValidationUseCase(IKeptOtherTeamValidationGateway validation, IUserAuthorization authorization)
{
    public async Task<OtherTeamValidationViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var held = await validation.ReadAsync(cancellationToken);
        return new(held.IsActive(), [.. held.Journal().Select(OtherTeamValidationDecisionViewModel.Of)], held.Version());
    }
}
