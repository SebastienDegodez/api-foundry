using System.Globalization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// Which import of one API the catalogue lists, its most recent version (decision Q1 of EP-001-S01, FR-101, FR-102):
/// dotted numbers compare as numbers, else the most recent import wins, else the ordinal text of the version. Extracted
/// from the catalogue's scenarios for its combinations (combinatorial economy), each row read in both orders.
/// </summary>
public sealed class VersionPrecedenceTest
{
    [Theory]
    [InlineData("2.3.0", "2026-12-09T10:12", "2.2.0", "2026-12-10T08:00", "2.3.0")]
    [InlineData("2.10.0", "2026-12-01T08:00", "2.9.0", "2026-12-09T10:12", "2.10.0")]
    [InlineData("v2.3.0", "2026-12-01T08:00", "2.2.0", "2026-12-09T10:12", "v2.3.0")]
    [InlineData("1.0", "2026-12-09T10:12", "1.0.1", "2026-12-01T08:00", "1.0.1")]
    [InlineData("2.3.0", "2026-12-01T08:00", "2.3.0-rc1", "2026-12-09T10:12", "2.3.0")]
    [InlineData("2.4.0-beta", "2026-12-01T08:00", "2.3.0", "2026-12-09T10:12", "2.4.0-beta")]
    [InlineData("latest", "2026-12-09T10:12", "2.3.0", "2026-12-01T08:00", "latest")]
    [InlineData("2.3", "2026-12-01T08:00", "2.3.0", "2026-12-09T10:12", "2.3.0")]
    [InlineData("2.3.0", "2026-12-09T10:12", "2.3.0-", "2026-12-01T08:00", "2.3.0")]
    [InlineData("alpha", null, "beta", "2026-12-01T08:00", "beta")]
    [InlineData("alpha", "2026-12-09T10:12", "beta", "2026-12-09T10:12", "beta")]
    public void The_most_recent_version_ranks_first(string version, string? importedAt, string other, string? otherImportedAt, string expectedListed)
    {
        var one = Entry(version, importedAt);
        var another = Entry(other, otherImportedAt);

        Assert.Equal(expectedListed, Version(VersionPrecedence.First(one, another)));
        Assert.Equal(expectedListed, Version(VersionPrecedence.First(another, one)));
    }

    private static CatalogueEntry Entry(string version, string? importedAt) => new(
        new ServedApi(ApiIdentity.Of("acme-payments", version), ApiProtocol.Rest),
        new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(At(importedAt))));

    private static DateTimeOffset? At(string? text) =>
        text is null ? null : DateTimeOffset.ParseExact(text, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string Version(CatalogueEntry entry) => entry.Api.Identity.Version.Value;
}
