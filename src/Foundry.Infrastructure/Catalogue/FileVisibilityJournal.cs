using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the visibility of the APIs in the folder the replicas share (A5.2):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/visibilities.jsonl</c>, one line per decision
/// (<see cref="VisibilityLines"/>), never kept twice under one identifier (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileVisibilityJournal(string directory, Action<string>? skipped = null) : IApiVisibilityJournalGateway, IKeptVisibilitiesGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".catalogue", "visibilities.jsonl"));
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<VisibilityDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        return VisibilityLines.DecisionsOf(await file.ReadAsync(cancellationToken), api, skipped);
    }

    public async Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) =>
        VisibilityLines.PrivateOf(await file.ReadAsync(cancellationToken), skipped);

    public Task RecordAsync(ApiName api, VisibilityDecisionId id, VisibilityDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return file.AppendUnlessAsync(lines => lines.Any(line => VisibilityLines.IdOf(line, skipped) == id.Text), VisibilityLines.LineOf(api, id, decision), cancellationToken);
    }
}
