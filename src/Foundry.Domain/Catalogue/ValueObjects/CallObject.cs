using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An object of the example, written as a target-typed object initializer of the model Kiota declares (FR-304, FR-410):
/// <c>new() { Amount = 1250, Reason = "duplicate" }</c>. A path in it names a member, then the members under it.
/// </summary>
public sealed record CallObject(ValueList<CallMember> Members) : CallValue
{
    internal override string Written(int depth) => Initializer([.. Members.Select(member => member.Written(depth + 1))], depth);

    /// <summary>Whether a member sits at this path (<c>reason</c>, <c>customer</c> then <c>name</c>).</summary>
    public bool Has(IReadOnlyList<string> path) => path.Count > 0 && Member(path[0]) is { } member && (path.Count == 1 || member.Value is CallObject inner && inner.Has(path.Skip(1).ToList()));

    /// <summary>The same object without the member at this path; unchanged when none sits there.</summary>
    public CallObject Without(IReadOnlyList<string> path) => path.Count == 1
        ? this with { Members = [.. Members.Where(member => member.Name != path[0])] }
        : this with { Members = [.. Members.Select(member => Inner(member, path))] };

    /// <summary>The same object with this value at this path, the objects on the way created when missing.</summary>
    public CallObject With(IReadOnlyList<string> path, CallValue value)
    {
        var inner = path.Count == 1 ? value : (Member(path[0])?.Value as CallObject ?? new CallObject([])).With(path.Skip(1).ToList(), value);
        return Member(path[0]) is null
            ? this with { Members = [.. Members, new CallMember(path[0], inner)] }
            : this with { Members = [.. Members.Select(member => member.Name == path[0] ? member with { Value = inner } : member)] };
    }

    private static CallMember Inner(CallMember member, IReadOnlyList<string> path) =>
        member.Name == path[0] && member.Value is CallObject inner ? member with { Value = inner.Without(path.Skip(1).ToList()) } : member;

    private CallMember? Member(string name) => Members.FirstOrDefault(member => member.Name == name);
}
