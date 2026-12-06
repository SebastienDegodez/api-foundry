using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Published read model: the transitions the examples of a contract describe (covered) on those they describe or the team
/// declares (possible), and the declared ones left to describe (E3.5). Evolution rule: additions only.
/// </summary>
public sealed record TransitionCoverage(int Covered, int Possible, ValueList<TransitionCoverage.MissingTransition> Missing)
{
    /// <summary>None covered on none possible.</summary>
    public static TransitionCoverage None() => new(0, 0, []);

    /// <summary>A transition left to describe: its state field (<c>status</c>), the state before (<c>PENDING</c>) and after (<c>CANCELLED</c>).</summary>
    public sealed record MissingTransition(string Field, string From, string To);
}
