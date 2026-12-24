using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the recette addresses of the APIs in the folder the replicas share (FR-502):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/recettes.jsonl</c>, one line per decision (<see cref="RecetteLines"/>),
/// never kept twice under one identifier (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileRecetteJournal(string directory, Action<string>? skipped = null) : IRecetteJournalGateway, IKeptRecettesGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".catalogue", "recettes.jsonl"));
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<RecetteDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        return RecetteLines.DecisionsOf(await file.ReadAsync(cancellationToken), api, skipped);
    }

    public async Task<IReadOnlyList<ApiRecetteDecision>> AboutAsync(IReadOnlySet<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        return RecetteLines.DecisionsOf(await file.ReadAsync(cancellationToken), apis, skipped);
    }

    public Task RecordAsync(ApiName api, RecetteDecisionId id, RecetteDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return file.AppendUnlessAsync(lines => lines.Any(line => RecetteLines.IdOf(line, skipped) == id.Text), RecetteLines.LineOf(api, id, decision), cancellationToken);
    }
}
