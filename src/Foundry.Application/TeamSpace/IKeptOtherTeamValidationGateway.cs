using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: whether a person of another team may validate a claim on an API (A4.7), read again on every call, so that a decision holds from the next one on.</summary>
public interface IKeptOtherTeamValidationGateway
{
    /// <summary>What the decisions of the administrators leave; fails with <see cref="OtherTeamValidationUnreadableException"/> when they cannot be read.</summary>
    Task<OtherTeamValidation> ReadAsync(CancellationToken cancellationToken);
}
