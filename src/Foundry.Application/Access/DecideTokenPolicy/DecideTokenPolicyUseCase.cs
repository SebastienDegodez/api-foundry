using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="DecideTokenPolicyCommand"/> (A6.2, principle 7): for an administrator of the instance signed in to the web page, never an
/// agent nor a personal token, which would open again what closes it. The change is applied to the policy as it stands when it is kept; one
/// that changes nothing records nothing, and one decided on another version than the one its author names is refused (<see cref="SettingChangedException"/>).
/// </summary>
public sealed class DecideTokenPolicyUseCase(ITokenPolicyJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecideTokenPolicyCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var person = (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Standing.Login;
        var change = command.Typed.Read();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held =>
        {
            held.Version().RequireAmong(command.ReadFrom);
            return held.Decide(change, new RoleTrace(person, clock.GetUtcNow()));
        }, budget.Token);
    }
}
