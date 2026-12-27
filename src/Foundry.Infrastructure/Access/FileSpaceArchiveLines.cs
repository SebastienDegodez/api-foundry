using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the folder the replicas share (A2.2): <c>&lt;foundry.decisions.directory&gt;/.access/space-archives.jsonl</c>,
/// appended under the exclusive lock of the file (<see cref="JsonLinesFile"/>), itself taken under that of the journal of the assignments,
/// always first, so that no API is assigned while a space is archived. A file of its own: a replica of an earlier version reads the journal of the
/// spaces, where such a line would close their creation.
/// </summary>
internal sealed class FileSpaceArchiveLines(string directory, IAssignmentLines assignments) : ISpaceArchiveLines
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".access", "space-archives.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public async Task AppendAsync(string id, Func<KeptArchiveLines, string?> next, CancellationToken cancellationToken)
    {
        var read = false;
        try
        {
            await assignments.AppendAsync(id, async (assigned, token) =>
            {
                read = true;
                await file.AppendAsync(archives => next(new KeptArchiveLines(archives, assigned)), token).ConfigureAwait(false);
                return null;
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (!read && error is (IOException or UnauthorizedAccessException))
        {
            throw new UnreadAssignmentsException(error);
        }
    }

    public Task AppendAloneAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) => file.AppendAsync(next, cancellationToken);
}
