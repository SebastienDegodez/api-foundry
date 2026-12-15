using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What techniques report besides their examples, in design order: the fields they could not cover (E1.2, E1.12) and what
/// they report instead of inventing an example: the notices on operations (E1.2) and the declared error responses no request
/// of the contract reaches (#626).
/// </summary>
public sealed record DesignReport
{
    /// <summary>Each gap once: a parameter and a body field of the same name are one field.</summary>
    public DesignReport(IEnumerable<CoverageGap> gaps, IEnumerable<DesignNotice> notices)
        : this(gaps, new DesignNotices(new ValueList<DesignNotice>(notices), []))
    {
    }

    /// <summary>Each gap once, and what the techniques report instead of inventing an example.</summary>
    public DesignReport(IEnumerable<CoverageGap> gaps, DesignNotices notices)
    {
        Gaps = new ValueList<CoverageGap>(gaps.Distinct());
        Notices = notices;
    }

    public ValueList<CoverageGap> Gaps { get; }

    public DesignNotices Notices { get; }

    internal static DesignReport None() => new([], []);

    /// <summary>This report followed by the other one.</summary>
    internal DesignReport Plus(DesignReport other) => new(Gaps.Concat(other.Gaps), Notices.Plus(other.Notices));
}
