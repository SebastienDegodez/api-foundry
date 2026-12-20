using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the reviews of the migration guides in the folder the replicas share (FR-304):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/migration-guides.jsonl</c>, one line per review
/// (<see cref="MigrationGuideLines"/>), so that two replicas never keep two reviews of one guide (<see cref="JsonLinesFile"/>).
/// </summary>
internal sealed class FileMigrationGuideJournal(string directory, Action<string>? skipped = null) : IMigrationGuideJournalGateway
{
    private readonly JsonLinesFile file = new(Path.Combine(Path.GetFullPath(directory), ".catalogue", "migration-guides.jsonl"));
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<MigrationGuideReviews> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        return MigrationGuideLines.ReviewsOf(await file.ReadAsync(cancellationToken), api, skipped);
    }

    public Task RecordAsync(ApiName api, MigrationGuideReview review, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(review);
        return file.AppendUnlessAsync(lines => MigrationGuideLines.ReviewsOf(lines, api, skipped).Of(review.Guide) is not null, MigrationGuideLines.LineOf(api, review), cancellationToken);
    }
}
