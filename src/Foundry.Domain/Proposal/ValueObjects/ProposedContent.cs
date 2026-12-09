using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What a proposal delivers: its subject, and its deliverables, its files with the coverage report the person
/// deciding sees.
/// </summary>
public sealed record ProposedContent(ProposalSubject Subject, Deliverables Deliverables)
{
    public ProposedContent(ProposalSubject subject, ProposedFiles files, CoverageReport report)
        : this(subject, new Deliverables(files, report))
    {
    }

    public ProposedFiles Files()
    {
        return Deliverables.Files;
    }

    internal ApiIdentity Api()
    {
        return Subject.Api;
    }

    public CoverageReport Report()
    {
        return Deliverables.Report;
    }

    internal ProposedContent Delivering(ProposedFiles files)
    {
        return new ProposedContent(Subject, new Deliverables(files, Report()));
    }

    internal BranchName DeliveryBranch(ProposalId proposal)
    {
        return Subject.DeliveryBranch(proposal);
    }

    internal ArchiveName ArchiveName()
    {
        return Subject.ArchiveName();
    }
}
