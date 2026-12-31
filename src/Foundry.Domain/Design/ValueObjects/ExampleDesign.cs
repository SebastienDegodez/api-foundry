using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What techniques designed, in design order: the examples, and the report of the fields they could not cover (E1.2,
/// E1.12) and of the notices on operations they report instead of inventing an example (E1.2).
/// </summary>
public sealed record ExampleDesign(ExampleSet Examples, DesignReport Report)
{
    public ExampleDesign(ExampleSet examples, ValueList<CoverageGap> gaps, ValueList<DesignNotice> notices)
        : this(examples, new DesignReport(gaps, notices))
    {
    }

    public static ExampleDesign None() => Of([]);

    /// <summary>A design of these examples, with nothing to report.</summary>
    internal static ExampleDesign Of(IReadOnlyList<Example> examples) => new(new ExampleSet(examples), DesignReport.None());

    /// <summary>A design of no example, reporting the error response no request of the contract reaches (#626).</summary>
    internal static ExampleDesign Unreached(UnreachableError error) => new(new ExampleSet([]), new DesignReport([], new DesignNotices([], [error])));

    /// <summary>These designs one after the other, joined at once however many they are.</summary>
    internal static ExampleDesign Joined(IEnumerable<ExampleDesign> designs)
    {
        IReadOnlyList<ExampleDesign> all = [.. designs];
        return new ExampleDesign(
            new ExampleSet([.. all.SelectMany(design => design.Examples.Stream())]),
            new DesignReport(all.SelectMany(design => design.Gaps()),
                new DesignNotices([.. all.SelectMany(design => design.Notices())], [.. all.SelectMany(design => design.Unreachable())])));
    }

    /// <summary>The fields the techniques could not cover, in design order.</summary>
    public ValueList<CoverageGap> Gaps() => Report.Gaps;

    /// <summary>The notices on operations, in design order.</summary>
    public ValueList<DesignNotice> Notices() => Report.Notices.OnOperations;

    /// <summary>The declared error responses no request of the contract reaches, given no example, in design order (#626).</summary>
    public ValueList<UnreachableError> Unreachable() => Report.Notices.OnErrors;

    /// <summary>This design followed by the other one.</summary>
    public ExampleDesign Plus(ExampleDesign other) => new(Examples.Plus(other.Examples), Report.Plus(other.Report));

    /// <summary>This design keeping only the examples the predicate accepts.</summary>
    internal ExampleDesign Keeping(Func<Example, bool> kept) => new(Examples.Keeping(kept), Report);
}
