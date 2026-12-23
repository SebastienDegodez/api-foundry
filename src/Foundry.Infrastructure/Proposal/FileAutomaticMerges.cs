using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The automatic merges in the folder the replicas share (E4.3), so that a restart keeps them: one JSON document each
/// (<see cref="AutomaticMergeFiles"/>), written beside the former and moved in place. They change under
/// <see cref="ProposalLocks"/>, which <see cref="FileProposalLocks"/> extends to every replica. A document that cannot be read
/// is skipped and told. <see cref="FileProposalStore"/> forgets a merge with its proposal.
/// </summary>
internal sealed class FileAutomaticMerges(string directory, Action<string>? skipped = null) : IAutomaticMergeRepository
{
    private readonly string directory = Path.GetFullPath(directory);
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(merge);
        var document = AutomaticMergeFiles.DocumentOf(directory, merge.TeamSpaceId(), merge.ProposalId());
        AutomaticMergeFiles.Prepare(document);
        await StoreFiles.ReplaceAsync(document, System.Text.Encoding.UTF8.GetBytes(StoredAutomaticMerge.TextOf(merge)), cancellationToken).ConfigureAwait(false);
    }

    public ValueTask ForgetAsync(AutomaticMerge merge, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(merge);
        cancellationToken.ThrowIfCancellationRequested();
        AutomaticMergeFiles.Forget(AutomaticMergeFiles.DocumentOf(directory, merge.TeamSpaceId(), merge.ProposalId()));
        return ValueTask.CompletedTask;
    }

    public async ValueTask<AutomaticMerge?> FindAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var merge = await ReadAsync(AutomaticMergeFiles.DocumentOf(directory, teamSpace, proposal), cancellationToken).ConfigureAwait(false);
        return merge is not null && merge.IsFor(proposal, teamSpace) ? merge : null;
    }

    public async ValueTask<IReadOnlyList<AutomaticMerge>> AwaitingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var awaiting = new List<AutomaticMerge>();
        foreach (var document in Documents())
        {
            if (await ReadOrSkipAsync(document, cancellationToken).ConfigureAwait(false) is { } merge && merge.IsAwaiting())
            {
                awaiting.Add(merge);
            }
        }

        return awaiting;
    }

    private List<string> Documents() => !Directory.Exists(directory)
        ? []
        : [.. Directory.EnumerateDirectories(directory).Select(AutomaticMergeFiles.FolderOf).Where(Directory.Exists)
            .SelectMany(merges => Directory.EnumerateFiles(merges, "*" + AutomaticMergeFiles.Suffix)).Order(StringComparer.Ordinal)];

    /// <summary>One document the system does not give keeps no other merge from its retry.</summary>
    private async Task<AutomaticMerge?> ReadOrSkipAsync(string document, CancellationToken cancellationToken)
    {
        try
        {
            return await ReadAsync(document, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            skipped(Printable.Of("Skipped an automatic merge that could not be read: " + refused.Message));
            return null;
        }
    }

    private async Task<AutomaticMerge?> ReadAsync(string document, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!File.Exists(document) || AutomaticMergeFiles.IsLinked(document))
        {
            return null;
        }

        try
        {
            return StoredAutomaticMerge.Read(await File.ReadAllTextAsync(document, cancellationToken).ConfigureAwait(false), skipped);
        }
        catch (FileNotFoundException)
        {
            return null; // forgotten with its proposal meanwhile
        }
    }
}
