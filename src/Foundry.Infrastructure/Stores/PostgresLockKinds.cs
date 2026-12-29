namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The kinds of rows a transaction of the PostgreSQL database locks per team space (<see cref="PostgresStateDatabase.LockAsync"/>,
/// design D4 of #618), and the pass of the projection a replica locks for the instance (design D5): the first key of the
/// advisory lock, one per table whose rows a transaction reads then rewrites. Kept in one place so that no two kinds share a
/// key.
/// </summary>
internal static class PostgresLockKinds
{
    /// <summary>The proposals of a team space (<c>proposals</c>).</summary>
    internal const int Proposals = 1;

    /// <summary>The contracts proposed from the traffic of a team space (<c>proposed_contracts</c>).</summary>
    internal const int ProposedContracts = 2;

    /// <summary>The last audits of a team space (<c>contract_audits</c>).</summary>
    internal const int ContractAudits = 3;

    /// <summary>The divergence decisions of a team space (<c>divergence_decisions</c>).</summary>
    internal const int DivergenceDecisions = 4;

    /// <summary>The pass of the catalogue projection of the instance, held for the whole pass by one replica (design D5).</summary>
    internal const int CatalogueProjection = 5;

    /// <summary>The discards of the memory of a team space, whose room is measured before one is added (<c>team_memory</c>).</summary>
    internal const int TeamMemory = 6;

    /// <summary>The slices of the AI calls of a team space (<c>ai_calls</c>).</summary>
    internal const int AiCalls = 7;

    /// <summary>The AI outputs of a team space (<c>ai_outputs</c>).</summary>
    internal const int AiOutputs = 8;

    /// <summary>One proposal of a team space, held while its automatic merge or the cancellation of an acceptance runs (<c>automatic_merges</c>).</summary>
    internal const int AutomaticMerges = 9;

    /// <summary>The journal of the partner companies of the instance, read before a decision is appended to it (<c>partner_companies</c>).</summary>
    internal const int PartnerCompanies = 10;

    /// <summary>The decisions about the partners of one API, whose name stands for the team space, read before an answer is appended to them (<c>partner_decisions</c>).</summary>
    internal const int PartnerDecisions = 11;

    /// <summary>The journal of the team spaces of the instance, read before a decision is appended to it (<c>team_space_decisions</c>).</summary>
    internal const int TeamSpaces = 12;

    /// <summary>The journal of the repositories of the team spaces of the instance, read before a decision is appended to it (<c>team_repository_decisions</c>).</summary>
    internal const int TeamRepositories = 13;

    /// <summary>The pass that writes and proposes the mocks of the partners, held for the whole pass by one replica (<c>partner_mocks</c>).</summary>
    internal const int PartnerMocks = 14;

    /// <summary>The journal of the assignments of the APIs of the instance, read before a decision is appended to it (<c>api_assignment_decisions</c>).</summary>
    internal const int ApiAssignments = 15;

    /// <summary>The journal of the requests to join the team spaces of the instance, read before one is made or answered (<c>space_join_requests</c>), held by a role given directly too.</summary>
    internal const int JoinRequests = 16;

    /// <summary>The journal of the trusted forges of the instance, read before a decision is appended to it (<c>trusted_forge_decisions</c>).</summary>
    internal const int TrustedForges = 17;

    /// <summary>The journal of the trusted pipelines of the instance, read before a decision is appended to it (<c>trusted_pipeline_decisions</c>).</summary>
    internal const int TrustedPipelines = 18;

    /// <summary>The journal of the claims on the APIs of the instance, read before one is made or answered (<c>api_claims</c>); a validation then holds <see cref="ApiAssignments"/> too, always second. Held too while an administrator decides whether another team may validate (<c>other_team_validation_decisions</c>).</summary>
    internal const int ApiClaims = 19;

    /// <summary>The journal of the deletions of the APIs of the instance, read before a decision is appended to it (<c>api_deletion_decisions</c>).</summary>
    internal const int ApiDeletions = 21;

    /// <summary>The journal of what the instance allows its personal tokens, read before a decision is appended to it (<c>personal_token_policy_decisions</c>).</summary>
    internal const int TokenPolicy = 20;

    /// <summary>The journal of the archived team spaces of the instance, read before a decision is appended to it (<c>space_archive_decisions</c>); the decision holds <see cref="ApiAssignments"/> too, always first.</summary>
    internal const int SpaceArchives = 23;

    /// <summary>The pass that does the scorings of the contracts, held for the whole pass by one replica (<c>scoring_tasks</c>).</summary>
    internal const int Scorings = 24;

    /// <summary>The journal of the agents of the people, read before a step is appended to it (<c>agent_steps</c>).</summary>
    internal const int Agents = 25;
}
