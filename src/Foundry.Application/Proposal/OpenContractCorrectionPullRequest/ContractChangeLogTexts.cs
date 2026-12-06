namespace Foundry.Application.Proposal;

/// <summary>
/// The warning of the opening of a contract correction's pull request, worded exactly as the Java
/// <c>ContractChangeTrace</c> log line was, every value made <see cref="Printable"/>.
/// </summary>
public static class ContractChangeLogTexts
{
    /// <summary>The journal could not keep the pull request opened.</summary>
    public static string JournalNotKept(string file, string? failure)
    {
        return "The pull request of " + Printable.Of(file) + " opened; the journal could not keep it: " + Printable.Of(failure);
    }
}
