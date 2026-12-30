using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What one change of a gRPC service does to a client, twice over: to the exchanges of the code already generated, in the binary form of
/// Protocol Buffers, <c>kept</c>, <c>binary</c> (kept, but for those in JSON, which name the fields), <c>uncertain</c> (a value may be misread) or
/// <c>broken</c>; and to that code once generated again, <c>kept</c> or <c>changed</c>. A field renamed keeps the ones and changes the other; one
/// renumbered, the other way round, without any error. The verdict stays that of <c>diff.classifier v1</c>.
/// </summary>
public sealed record ChangeEffectsViewModel(string Exchanges, string Code)
{
    private const string Kept = "kept";
    private const string Binary = "binary";
    private const string Uncertain = "uncertain";
    private const string Broken = "broken";
    private const string Changed = "changed";

    /// <summary>The effects of a change of a gRPC service; none for one of another API.</summary>
    internal static ChangeEffectsViewModel? Of(OperationKey operation, ApiChangeViewModel change) => SchemaElement.OfGrpc(operation) is null ? null : Of(change);

    private static ChangeEffectsViewModel Of(ApiChangeViewModel change) => (change.Kind, change.Sign) switch
    {
        ("renumbered" or "reused", _) => new(Broken, Kept),
        ("unreserved", _) => new(Uncertain, Kept),
        ("renamed" or "regrouped-alike" or "presence", _) or ("field", "removed") => new(Binary, Changed),
        ("retyped-alike", _) => new(Uncertain, Changed),
        ("enum-value", "added") => new(change.Verdict == "risky" ? Uncertain : Kept, Kept),
        ("obsolete", _) or (_, "added") when change.Verdict == "compatible" => new(Kept, Kept),
        _ => new(Broken, Changed),
    };
}
