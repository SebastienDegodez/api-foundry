namespace Foundry.Domain.ContractScores.Contributions;

/// <summary>What Foundry and Microcks hold for an API beside its contract: what they show of the contract in use, and who and what rely on it.</summary>
public sealed record ApiInUse(ContractInUse Contract, ApiTies Ties)
{
    /// <summary>When its traffic was last compared with its contract; none when it never was.</summary>
    public DateTimeOffset? ComparedAt() => Contract.Followed.Traffic.At;
}

/// <summary>The contract in use: its operations with an example, and what Foundry follows of it.</summary>
public sealed record ContractInUse(ExemplifiedOperations Operations, FollowedContract Followed);

/// <summary>
/// The operations of an API with an example: those the mock answers, whoever wrote the example, and those with an example a person
/// reviewed, delivered and imported in Microcks.
/// </summary>
public sealed record ExemplifiedOperations(Share Mocked, Share Reviewed);

/// <summary>What Foundry follows of a contract: its traffic, and its changes, one to tell since the version before it, none without any.</summary>
public sealed record FollowedContract(ComparedTraffic Traffic, Share Changes);

/// <summary>The last comparison of a contract with its observed traffic: when, none when there never was one, and whether every divergence was settled.</summary>
public sealed record ComparedTraffic(DateTimeOffset? At, bool Settled);

/// <summary>Who and what rely on an API that Foundry knows: a team that owns it, and an SDK generated from its contract.</summary>
public sealed record ApiTies(bool Owned, bool HasSdk);
