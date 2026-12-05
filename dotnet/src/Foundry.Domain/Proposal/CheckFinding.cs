namespace Foundry.Domain.Proposal;

/// <summary>What a check found in a document: its reason and where (E1.10).</summary>
public sealed record CheckFinding(FindingReason Reason, FindingTarget Target)
{
    public CheckFinding(FindingReason reason, string path, string detail)
        : this(reason, new FindingTarget(new DocumentPath(path), new FindingDetail(detail)))
    {
    }

    public string Path()
    {
        return Target.Path.Value;
    }

    public string Detail()
    {
        return Target.Detail.Value;
    }
}
