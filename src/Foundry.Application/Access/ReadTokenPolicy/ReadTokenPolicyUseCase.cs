using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Reads what the instance allows its personal tokens, and who decided it (A6.2), for its administrators alone, signed in to the web page.</summary>
public sealed class ReadTokenPolicyUseCase(IKeptTokenPolicyGateway policies, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public async Task<TokenPolicyJournalViewModel> HandleAsync(CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        _ = signedIn.Read() ?? throw new WebSignInRequiredException();
        var held = await policies.ReadAsync(cancellationToken);
        return new(TokenPolicyViewModel.Of(held.InForce()), [.. held.Journal().Select(TokenPolicyDecisionViewModel.Of)], held.Version());
    }
}
