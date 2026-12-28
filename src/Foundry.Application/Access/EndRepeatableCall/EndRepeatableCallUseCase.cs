using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="EndRepeatableCallCommand"/>: the answer is remembered for the next calls; a call that was refused is forgotten, and its key serves again.</summary>
public sealed class EndRepeatableCallUseCase(IRepeatableCallRepository calls, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(EndRepeatableCallCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        if (command.Answer is not { } answer)
        {
            await calls.RemoveAsync(command.Id, budget.Token);
            return;
        }

        RepeatableCall call = new(command.Id, new CallRecord(command.Print, answer));
        await calls.SaveAsync(call, call.RememberedUntil(clock.GetUtcNow()), budget.Token);
    }
}
