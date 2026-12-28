using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="ReadFirstAnswerQuery"/>: none when the key never served, or is no longer remembered.</summary>
public sealed class ReadFirstAnswerUseCase(IRepeatableCallRepository calls, IUserAuthorization authorization)
{
    /// <exception cref="IdempotencyKeyReusedException">The key served for something else.</exception>
    /// <exception cref="FirstCallRunningException">The first call has no answer yet.</exception>
    /// <exception cref="SecretShownOnceException">The first answer held a secret, shown that once.</exception>
    public async Task<string?> HandleAsync(ReadFirstAnswerQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        return (await calls.FindAsync(query.Id, cancellationToken))?.AnswerTo(query.Print);
    }
}
