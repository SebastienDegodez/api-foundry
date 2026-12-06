using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What a decision is about: one divergence of one API (E2.10).</summary>
public sealed record DivergenceSubject(ApiIdentity Api, DivergencePoint Point)
{
    /// <summary>The rule of the divergence.</summary>
    public DivergenceRule Rule() => Point.Key.Rule;
}
