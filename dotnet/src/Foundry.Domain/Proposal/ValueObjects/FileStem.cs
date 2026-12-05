using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The file-name stem of what a proposal delivers: <c>api-pastry-2.0</c>.</summary>
public sealed record FileStem(string Value)
{
    internal BranchName DeliveryBranch(ProposalId proposal)
    {
        string stem = Regex.Replace(Value, "[^A-Za-z0-9._-]+", "-");
        stem = Regex.Replace(stem, @"\.{2,}", ".");
        stem = Regex.Replace(stem, @"^\.+", "");
        return new BranchName("foundry/" + stem + "-" + proposal.ShortForm());
    }

    internal ArchiveName ArchiveName()
    {
        return new ArchiveName(Value + "-examples.zip");
    }
}
