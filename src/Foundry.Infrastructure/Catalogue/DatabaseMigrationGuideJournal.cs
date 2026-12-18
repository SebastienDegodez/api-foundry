using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the reviews of the migration guides in the database of the instance's state, SQLite or PostgreSQL
/// (FR-304, PRD of the portal §12): one row of <c>migration_guide_reviews</c> per review, keyed by the API and the guide,
/// holding the very JSON line the file mode appends (<see cref="FileMigrationGuideJournal"/>); a second review of one guide
/// is never kept (the key refuses it), never rewritten. A row it cannot read is skipped and reported.
/// </summary>
internal sealed class DatabaseMigrationGuideJournal(IStateDatabase database, Action<string>? skipped = null) : IMigrationGuideJournalGateway
{
    private const string Insert = "INSERT INTO migration_guide_reviews (api, guide, line) VALUES (@api, @guide, @line) ON CONFLICT (api, guide) DO NOTHING";
    private const string Select = "SELECT line FROM migration_guide_reviews WHERE api = @api ORDER BY guide";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<MigrationGuideReviews> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var lines = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@api", api.Value)).ConfigureAwait(false);
        return MigrationGuideLines.ReviewsOf(lines, api, skipped);
    }

    public async Task RecordAsync(ApiName api, MigrationGuideReview review, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(review);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@api", api.Value), ("@guide", review.Guide.Text), ("@line", MigrationGuideLines.LineOf(api, review))).ConfigureAwait(false);
    }
}
