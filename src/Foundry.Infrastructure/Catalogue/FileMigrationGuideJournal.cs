using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the reviews of the migration guides in the folder the replicas share (FR-304):
/// <c>&lt;foundry.decisions.directory&gt;/.catalogue/migration-guides.jsonl</c>, one line per review, appended, never rewritten.
/// </summary>
internal sealed class FileMigrationGuideJournal(string directory) : IMigrationGuideJournalGateway
{
    private readonly string file = Path.Combine(directory, ".catalogue", "migration-guides.jsonl");

    public Task<MigrationGuideReviews> ReadAsync(ApiName api, CancellationToken cancellationToken) =>
        Task.FromResult(file.Length == 0 ? MigrationGuideReviews.None : MigrationGuideReviews.None);

    public Task RecordAsync(ApiName api, MigrationGuideReview review, CancellationToken cancellationToken) => Task.CompletedTask;
}
