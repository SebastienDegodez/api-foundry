namespace Foundry.Domain.Design;

/// <summary>One segment of a <see cref="PathPattern"/>: fixed, or a named parameter (E2.8).</summary>
public interface IPatternSegment
{
    /// <summary>As written in the pattern: <c>orders</c>, <c>{orderId}</c>.</summary>
    string Text { get; }

    /// <summary>Whether one segment of an observed path fits it.</summary>
    bool Fits(PathSegment segment);

    /// <summary>The parameter it names, if it names one.</summary>
    NamedSegment? Named();

    /// <summary>
    /// Whether it may stand, in a person's correction, where the proposed segment stood: a fixed segment unchanged, a
    /// parameter renamed, or a parameter written as the fixed segment it is (E2.12).
    /// </summary>
    bool Corrects(IPatternSegment proposed);
}
