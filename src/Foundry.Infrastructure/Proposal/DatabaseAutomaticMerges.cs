using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The automatic merges in the database of the instance's state, SQLite or PostgreSQL (E4.3): one row of
/// <c>automatic_merges</c> each, holding the very JSON document the file mode writes (<see cref="FileAutomaticMerges"/>) with its
/// state, which the retries select by. They change under <see cref="ProposalLocks"/>. The proposal stores forget a merge with
/// its proposal (<see cref="ForgetOrphans"/>).
/// </summary>
internal sealed class DatabaseAutomaticMerges(IStateDatabase database, Action<string>? skipped = null) : IAutomaticMergeRepository
{
    /// <summary>Deletes the merges of the team space <c>@team</c> whose proposal is no longer kept.</summary>
    internal const string ForgetOrphans =
        "DELETE FROM automatic_merges WHERE team_space = @team AND NOT EXISTS (SELECT 1 FROM proposals WHERE proposals.team_space = automatic_merges.team_space AND proposals.id = automatic_merges.proposal_id)";

    private const string Upsert =
        "INSERT INTO automatic_merges (team_space, proposal_id, state, document) VALUES (@team, @proposal, @state, @document) ON CONFLICT (team_space, proposal_id) DO UPDATE SET state = excluded.state, document = excluded.document";
    private const string Delete = "DELETE FROM automatic_merges WHERE team_space = @team AND proposal_id = @proposal";
    private const string Select = "SELECT document FROM automatic_merges WHERE team_space = @team AND proposal_id = @proposal";
    private const string SelectAwaiting = "SELECT document FROM automatic_merges WHERE state IN (@awaiting, @merging) ORDER BY team_space, proposal_id";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(merge);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken, ("@team", merge.TeamSpaceId().Value),
            ("@proposal", merge.ProposalId().Value), ("@state", merge.Status().State.ToString()), ("@document", StoredAutomaticMerge.TextOf(merge))).ConfigureAwait(false);
    }

    public async ValueTask ForgetAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(merge);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Delete, cancellationToken, ("@team", merge.TeamSpaceId().Value), ("@proposal", merge.ProposalId().Value)).ConfigureAwait(false);
    }

    public async ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        (await ReadAsync(Select, cancellationToken, ("@team", teamSpace.Value), ("@proposal", proposal.Value)).ConfigureAwait(false)).SingleOrDefault();

    public async ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken) =>
        await ReadAsync(SelectAwaiting, cancellationToken, ("@awaiting", nameof(MergeState.Awaiting)), ("@merging", nameof(MergeState.Merging))).ConfigureAwait(false);

    private async Task<List<AutomaticMerge>> ReadAsync(string query, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var documents = await StateCommands.TextsAsync(connection, null, query, cancellationToken, parameters).ConfigureAwait(false);
        return [.. documents.Select(document => StoredAutomaticMerge.Read(document, skipped)).OfType<AutomaticMerge>()];
    }
}
