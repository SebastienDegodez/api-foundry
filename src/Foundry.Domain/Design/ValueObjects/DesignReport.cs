using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What techniques report besides their examples, in design order: the fields they could not cover (E1.2, E1.12) and the
/// notices on operations they report instead of inventing an example (E1.2).
/// </summary>
public sealed record DesignReport
{
    /// <summary>Each gap once: a parameter and a body field of the same name are one field.</summary>
    public DesignReport(IEnumerable<CoverageGap> gaps, IEnumerable<DesignNotice> notices)
    {
        Gaps = new ValueList<CoverageGap>(gaps.Distinct());
        Notices = new ValueList<DesignNotice>(notices);
    }

    public ValueList<CoverageGap> Gaps { get; }

    public ValueList<DesignNotice> Notices { get; }

    internal static DesignReport None() => new([], []);

    /// <summary>This report followed by the other one.</summary>
    internal DesignReport Plus(DesignReport other) => new(Gaps.Concat(other.Gaps), Notices.Concat(other.Notices));
}
