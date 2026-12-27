using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the journal in the folder the replicas share (A4.7): <c>&lt;foundry.decisions.directory&gt;/.access/other-team-validation.jsonl</c>,
/// appended under the exclusive lock of the claims (<see cref="FileApiClaimLines"/>), then its own, so that no claim is answered meanwhile. A last line
/// cut short may have disabled the validation: it is refused, as a damaged one is (<see cref="JsonLinesFile.RefusingATornEnd"/>).
/// </summary>
internal sealed class FileOtherTeamValidationLines(string directory) : IOtherTeamValidationLines
{
    private readonly JsonLinesFile claims = FileApiClaimLines.FileIn(directory);
    private readonly JsonLinesFile file = JsonLinesFile.RefusingATornEnd(Path.Combine(Path.GetFullPath(directory), ".access", "other-team-validation.jsonl"));

    public Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken) => file.ReadAsync(cancellationToken);

    public Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken) => claims.AppendAsync(async (_, token) =>
    {
        await file.AppendAsync(next, token).ConfigureAwait(false);
        return null;
    }, cancellationToken);
}
