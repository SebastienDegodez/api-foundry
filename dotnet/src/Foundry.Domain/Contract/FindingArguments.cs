using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// What a finding names (a reference, a spelling, an OWASP category): the arguments of its reason, never its text (E1.21).
/// </summary>
public sealed record FindingArguments(ValueList<string> Values)
{
    public static FindingArguments None() => new([]);

    public static FindingArguments Of(string value) => new([value]);
}
