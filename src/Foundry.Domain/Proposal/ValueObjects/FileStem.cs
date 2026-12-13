using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The file-name stem of what a proposal delivers: <c>api-pastry-2.0</c>.</summary>
public sealed partial record FileStem(string Value)
{
    internal BranchName DeliveryBranch(ProposalId proposal)
    {
        string stem = OutsideBranchName().Replace(Value, "-");
        stem = RepeatedDots().Replace(stem, ".");
        stem = LeadingDots().Replace(stem, "");
        return new BranchName("foundry/" + stem + "-" + proposal.ShortForm());
    }

    internal ArchiveName ArchiveName()
    {
        return new ArchiveName(Value + "-examples.zip");
    }

    [GeneratedRegex("[^A-Za-z0-9._-]+")]
    private static partial Regex OutsideBranchName();

    [GeneratedRegex(@"\.{2,}")]
    private static partial Regex RepeatedDots();

    [GeneratedRegex(@"^\.+")]
    private static partial Regex LeadingDots();
}
