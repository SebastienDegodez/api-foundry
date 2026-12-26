namespace Foundry.Domain.TeamContext;

/// <summary>
/// What was done of a claim on an API. Validating it is none of them: it is the decision that assigns the API, in the journal of the
/// assignments, which closes every claim on that API.
/// </summary>
public enum ApiClaimStep
{
    /// <summary>A person claimed the API for their space.</summary>
    Claim = 1,

    /// <summary>A person of the space took the claim back.</summary>
    Withdrawal = 2,

    /// <summary>An administrator of the instance refused it.</summary>
    Refusal = 3,
}
