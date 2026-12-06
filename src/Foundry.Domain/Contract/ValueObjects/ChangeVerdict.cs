namespace Foundry.Domain.Contract;

/// <summary>
/// What one change does to the consumers of a contract, by <c>diff.classifier v1</c> (E1.14): nothing they rely on,
/// something clients may not handle (a warning), or something that breaks them. From the least to the most severe.
/// </summary>
public enum ChangeVerdict
{
    Compatible,
    Risky,
    Breaking,
}

/// <summary>What a <see cref="ChangeVerdict"/> does.</summary>
public static class ChangeVerdictExtensions
{
    /// <summary>The more severe of the two.</summary>
    public static ChangeVerdict Worst(this ChangeVerdict verdict, ChangeVerdict other) => (ChangeVerdict)Math.Max((int)verdict, (int)other);

    /// <summary>The verdict as written: <c>breaking</c>.</summary>
    public static string Identifier(this ChangeVerdict verdict) => verdict.ToString().ToLowerInvariant();
}
