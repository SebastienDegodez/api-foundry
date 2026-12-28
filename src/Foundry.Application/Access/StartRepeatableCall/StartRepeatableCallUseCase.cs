using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="StartRepeatableCallCommand"/>: the key is taken before anything is made, so that of two calls at once one alone goes on.</summary>
public sealed class StartRepeatableCallUseCase(IRepeatableCallRepository calls, TimeProvider clock, IUserAuthorization authorization)
{
    /// <exception cref="FirstCallRunningException">Another call took the key first.</exception>
    public async Task HandleAsync(StartRepeatableCallCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var call = RepeatableCall.Started(command.Id, command.Print);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await calls.AddAsync(call, call.RememberedUntil(clock.GetUtcNow()), budget.Token);
    }
}
