using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The mocks of a partner company as one JSON document (FR-604), the same in the file and in the database of the state: the
/// company and, for each API open to it whose mock could be written, its name, its version, the text of its two files, what they
/// count, when they were asked for, the last decision they take into account and the contracts written since; and the print of what
/// they were all written from. A document that cannot be read counts as none
/// and is reported: the mocks of the company stay as they are until the next pass writes it again.
/// </summary>
internal static class PartnerMockDocuments
{
    internal static byte[] DocumentOf(PartnerCompanyId company, PartnerMocks mocks) => JsonSerializer.SerializeToUtf8Bytes(
        new StoredPartnerMocks(company.Text, mocks.WrittenFrom?.Digest, [.. mocks.All.Select(Stored)]), StoredPartnerMocksJson.Default.StoredPartnerMocks);

    /// <summary>The mocks this document holds, when it is that of <paramref name="company"/>; none when it cannot be read, reported to <paramref name="skipped"/>.</summary>
    internal static PartnerMocks? MocksOf(ReadOnlySpan<byte> document, PartnerCompanyId company, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(document, StoredPartnerMocksJson.Default.StoredPartnerMocks) is { } stored && stored.Company == company.Text
                ? new PartnerMocks(stored.Mocks.Select(mock => Read(mock, company)).ToValueList()) { WrittenFrom = PrintOf(stored) }
                : Skipped(skipped);
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException)
        {
            return Skipped(skipped);
        }
    }

    private static PartnerMockPrint? PrintOf(StoredPartnerMocks stored) => stored.WrittenFrom is { } print ? new PartnerMockPrint(print) : null;

    private static StoredPartnerMock Stored(PartnerMock mock)
    {
        var (api, _, (version, contract, examples, (operations, served)), (requestedAt, decidedAt)) = mock;
        return new(api.Value, version.Value, contract, examples, operations, served, StoreFiles.InstantText(requestedAt), StoreFiles.InstantText(decidedAt), [.. mock.SinceDecision.Select(contract => contract.Value)]);
    }

    private static PartnerMock Read(StoredPartnerMock mock, PartnerCompanyId company)
    {
        var api = new ApiName(mock.Api);
        return new PartnerMock(api, PartnerMockName.Of(api, company),
            new PartnerMockFiles(new ApiVersion(mock.Version), mock.Contract, mock.Examples, new PartnerMockCounts(mock.Operations, mock.Served)),
            new PartnerMockDates(StoreFiles.Instant(mock.RequestedAt), StoreFiles.Instant(mock.DecidedAt)))
        {
            SinceDecision = mock.SinceDecision.Select(contract => new BlobId(contract)).ToValueList(),
        };
    }

    private static PartnerMocks? Skipped(Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("Ignored the mocks of a partner company that cannot be read");
        return null;
    }
}

/// <summary>The mocks of a partner company as stored. Additions only.</summary>
internal sealed record StoredPartnerMocks(string Company, string? WrittenFrom, IReadOnlyList<StoredPartnerMock> Mocks);

/// <summary>A mock as stored: its API and version, its two files, how many operations it describes and examples it serves, its two instants, and the contracts written since the last decision.</summary>
internal sealed record StoredPartnerMock(string Api, string Version, string Contract, string Examples, int Operations, int Served, string RequestedAt, string DecidedAt, IReadOnlyList<string> SinceDecision);

/// <summary>The JSON of the mocks, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredPartnerMocks))]
internal sealed partial class StoredPartnerMocksJson : JsonSerializerContext;
