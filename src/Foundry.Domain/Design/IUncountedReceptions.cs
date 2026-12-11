namespace Foundry.Domain.Design;

/// <summary>
/// The receptions of a team space a replica has not counted yet, counted on demand (FR-102, FR-103): the counts of a
/// replica ask it for what came after the last reception they counted, so that each exchange is counted once.
/// </summary>
/// <remarks>Kept in Domain, as <c>IProposedContractRecording</c>: the aggregate receives it, and Domain cannot reference Application.</remarks>
public interface IUncountedReceptions
{
    /// <summary>The counts of every reception kept; none when nothing was received.</summary>
    CountedReceptions? Every();

    /// <summary>The counts of the receptions received after that one; none when nothing was received since.</summary>
    CountedReceptions? After(DateTimeOffset lastCounted);
}
