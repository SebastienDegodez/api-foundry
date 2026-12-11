using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The traffic counts of every replica of a team space added up, told to whoever reads them (FR-102, FR-103): since when
/// they count, when some replica counted, then the counts of each API.
/// </summary>
/// <remarks>Kept in Domain, as <c>IProposedContractRecording</c>: Domain cannot reference Application.</remarks>
public interface ITrafficSumRecording
{
    void Since(CountingSince since);

    /// <summary>Where the counts of that API are told.</summary>
    ITrafficCountsRecording Api(ApiIdentity api);
}
