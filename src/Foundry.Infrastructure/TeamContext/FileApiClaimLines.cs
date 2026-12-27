using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the claims in the folder the replicas share (A4.4): <c>&lt;foundry.decisions.directory&gt;/.access/api-claims.jsonl</c>, whose
/// exclusive lock (<see cref="JsonLinesFile"/>) is held while anything is decided on a claim, the assignment a validation gives included; that
/// one is decided under the lock of the journal of the assignments too, always taken second, so that no API assigned directly comes in between.
/// A file of its own: a replica of an earlier version reads the journal of the assignments, where such a line would stop it.
/// </summary>
internal sealed class FileApiClaimLines(string directory, IAssignmentLines assignments) : IApiClaimLines
{
    private readonly JsonLinesFile file = FileIn(directory);

    public async Task<KeptClaimLines> ReadAsync(CancellationToken cancellationToken) =>
        new(await file.ReadAsync(cancellationToken).ConfigureAwait(false), await assignments.ReadAsync(cancellationToken).ConfigureAwait(false));

    public Task AppendAsync(Func<KeptClaimLines, CancellationToken, Task<string>> next, CancellationToken cancellationToken) => file.AppendAsync(
        async (lines, token) => await next(new KeptClaimLines(lines, await assignments.ReadAsync(token).ConfigureAwait(false)), token).ConfigureAwait(false), cancellationToken);

    public Task AssignAsync(string id, Func<KeptClaimLines, CancellationToken, Task<string>> next, CancellationToken cancellationToken) => file.AppendAsync(async (lines, token) =>
    {
        await assignments.AppendAsync(id, async (assigned, stop) => await next(new KeptClaimLines(lines, assigned), stop).ConfigureAwait(false), token).ConfigureAwait(false);
        return null;
    }, cancellationToken);

    /// <summary>The file of the claims in this folder, whose lock is held while anything is decided on one.</summary>
    internal static JsonLinesFile FileIn(string directory) => new(Path.Combine(Path.GetFullPath(directory), ".access", "api-claims.jsonl"));
}
