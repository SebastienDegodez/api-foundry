namespace Foundry.Application.Proposal;

/// <summary>The contract change log of an instance that keeps none.</summary>
internal sealed class NoContractChangeLog : IContractChangeLog
{
    public void JournalNotKept(string file, string? failure)
    {
    }
}
