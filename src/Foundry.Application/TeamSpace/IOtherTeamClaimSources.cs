using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: what a person of another team needs beside the journal of the claims (A4.6): what any claim reads, and whether the instance lets them validate (A4.7).</summary>
public interface IOtherTeamClaimSources : IApiClaimSources
{
    /// <summary>Whether another team may validate, at this very moment (<see cref="IKeptOtherTeamValidationGateway.ReadAsync"/>).</summary>
    Task<OtherTeamValidation> OtherTeamValidationAsync(CancellationToken cancellationToken);
}
