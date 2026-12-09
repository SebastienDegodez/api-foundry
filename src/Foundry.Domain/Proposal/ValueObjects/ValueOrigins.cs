using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The kinds of origin of the values of an example, each once, in the order of <see cref="OriginKind"/> (FR-104): the
/// provenance the delivered examples journal keeps. Never a value, never the text of an origin, which may name a
/// dictionary, a skill or a model: only its kind (NFR-02). An example that traces no value has none.
/// </summary>
public sealed record ValueOrigins(ValueList<OriginKind> Kinds)
{
    public static ValueOrigins Of(ItemValues traced)
    {
        return new ValueOrigins(ConfidenceScore.Of(traced).Shares.Select(share => share.Kind).ToValueList());
    }
}
