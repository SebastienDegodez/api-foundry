using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of every replica of a team space added up, told to whoever reads them (FR-102, FR-103): since when
/// they count, when some replica counted, then, for each API, its last hour of counts and its counts.
/// </summary>
/// <remarks>Kept in Domain, as <c>IProposedContractRecording</c>: Domain cannot reference Application.</remarks>
public interface ITrafficSumRecording
{
    void Since(CountingSince since);

    /// <summary>The last hour of reception of that API with something counted.</summary>
    void LastHour(ApiIdentity api, CountedHour hour);

    /// <summary>Where the counts of that API are told.</summary>
    ITrafficCountsRecording Api(ApiIdentity api);
}
