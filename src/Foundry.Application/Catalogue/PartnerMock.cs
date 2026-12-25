using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The mock of an API for one partner company, as the pass of the partner views writes it (FR-604, FR-602): the contract and
/// the examples of the open part alone, how many operations and examples they hold, when what they hold was asked for, and the
/// last decision of the owner team they take into account. What is proposed to the sandbox repository is read from it alone.
/// </summary>
public sealed record PartnerMock(ApiName Api, PartnerMockName Name, PartnerMockFiles Files, PartnerMockDates Dates);

/// <summary>
/// The two files of a mock, with the version of the contract they come from: the OpenAPI contract of the open part, titled by
/// the name of the mock, and the examples Microcks answers with.
/// </summary>
public sealed record PartnerMockFiles(ApiVersion Version, string Contract, string Examples, PartnerMockCounts Counts)
{
    /// <summary>The name of the contract in the folder of the mock.</summary>
    public const string ContractFile = "openapi.json";

    /// <summary>The name of the examples in the folder of the mock.</summary>
    public const string ExamplesFile = "examples.yaml";
}

/// <summary>How many operations the contract of a mock describes, and how many examples it answers with.</summary>
public sealed record PartnerMockCounts(int Operations, int Examples);

/// <summary>
/// When the owner team, or a new version, asked for what the mock holds, and the instant of the last decision it takes into
/// account: a decision made since is not in it yet.
/// </summary>
public sealed record PartnerMockDates(DateTimeOffset RequestedAt, DateTimeOffset DecidedAt);

/// <summary>
/// The mocks of one partner company, first-class: one per API open to it whose mock could be written. An API without one is
/// not served, rather than served with what the owner team no longer shows.
/// </summary>
public sealed record PartnerMocks(ValueList<PartnerMock> All)
{
    /// <summary>No mock.</summary>
    public static PartnerMocks None { get; } = new([]);

    /// <summary>The mock of this API; none when it has none.</summary>
    public PartnerMock? Of(ApiName api) => All.FirstOrDefault(mock => mock.Api == api);
}
