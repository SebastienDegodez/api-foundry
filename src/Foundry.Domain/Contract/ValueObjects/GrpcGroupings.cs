namespace Foundry.Domain.Contract;

/// <summary>What two versions say at the same place.</summary>
internal sealed record WasAndBecomes(string Was, string Becomes)
{
    /// <summary><c>2 → 5</c>.</summary>
    internal string Text() => $"{Was} → {Becomes}";
}

/// <summary>How many of the fields both versions of a message have are in each of its exclusive choices, in one version, in the other and in both.</summary>
internal sealed class GrpcGroupings
{
    private readonly Dictionary<(ChangeSign Side, string Group), int> sizes;
    private readonly Dictionary<WasAndBecomes, int> both;

    internal GrpcGroupings(IEnumerable<WasAndBecomes> fields)
    {
        IReadOnlyList<WasAndBecomes> all = [.. fields];
        sizes = all.Select(field => (ChangeSign.Removed, field.Was)).Concat(all.Select(field => (ChangeSign.Added, field.Becomes))).CountBy(member => member).ToDictionary();
        both = all.CountBy(field => field).ToDictionary();
    }

    /// <summary>Whether a field in the first of these choices, then in the second one, is beside the same fields in both; a field in none is alone.</summary>
    internal bool HoldTheSame(WasAndBecomes groups)
    {
        var common = groups.Was.Length == 0 || groups.Becomes.Length == 0 ? 1 : both[groups];
        return SizeOf(ChangeSign.Removed, groups.Was) == common && SizeOf(ChangeSign.Added, groups.Becomes) == common;
    }

    private int SizeOf(ChangeSign side, string group) => group.Length == 0 ? 1 : sizes[(side, group)];
}
