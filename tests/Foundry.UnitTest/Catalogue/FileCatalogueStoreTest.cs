using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The catalogue kept in the directory the replicas share (EP-001-S01, FR-101): its internal view written whole and read
/// back, nothing before the first pass, a document it cannot read counted as none; one replica projects at a time.
/// </summary>
public sealed class FileCatalogueStoreTest : IDisposable
{
    private static readonly DateTimeOffset PassedAt = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-catalogue-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void The_catalogue_written_by_a_pass_is_read_back_whole_and_alone_in_its_folder()
    {
        var catalogue = InternalCatalogue.Of(
        [
            Entry("acme-payments", "2.3.0", ApiOwner.Of([new TeamSpaceId("payments-team")]), new DateTimeOffset(2026, 12, 9, 10, 12, 0, TimeSpan.Zero)),
            Entry("geo-referential", "1.3.0", ApiOwner.Common(), null),
            Entry("legacy-invoices", "1.0.0", ApiOwner.Unknown(), new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)),
        ], PassedAt);

        Store().Write(catalogue);
        var read = Store().Read();

        Assert.Equal(catalogue.Entries, read?.Entries);
        Assert.Equal(PassedAt, read?.ProjectedAt);
        Assert.Equal(["internal.json"], Directory.EnumerateFiles(Path.Combine(directory, ".catalogue")).Select(Path.GetFileName));
    }

    [Fact]
    public void Before_the_first_pass_there_is_no_catalogue() => Assert.Null(Store().Read());

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{\"projectedAt\":\"2026-12-09T10:20:00Z\",\"apis\":[{\"name\":\"acme-payments\",\"version\":\"2.3.0\",\"protocol\":\"REST\",\"owner\":{\"knowledge\":\"PERHAPS\",\"teams\":[]}}]}")]
    public void A_document_that_cannot_be_read_counts_as_no_catalogue_and_is_told(string content)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue"));
        File.WriteAllText(Path.Combine(directory, ".catalogue", "internal.json"), content);

        Assert.Null(Store().Read());
        Assert.Single(skipped);
    }

    [Fact]
    public void A_replica_that_finds_the_projection_lock_held_skips_its_pass()
    {
        var passes = 0;
        var projection = new CatalogueProjectionLock(directory);
        Assert.True(projection.Alone(() => passes++));

        bool ran;
        using (new FileStream(Path.Combine(directory, ".catalogue", "projection.lock"), FileMode.Open, FileAccess.Write, FileShare.None))
        {
            ran = projection.Alone(() => passes++);
        }

        Assert.False(ran);
        Assert.Equal(1, passes);
        Assert.True(projection.Alone(() => passes++));
        Assert.Equal(2, passes);
    }

    private FileCatalogueStore Store() => new(directory, skipped.Add);

    private static CatalogueEntry Entry(string name, string version, ApiOwner owner, DateTimeOffset? importedAt) =>
        new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(importedAt)));
}
