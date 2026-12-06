using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Why the traffic departs from a contract there: the rule of <c>diff.classifier v1</c> that found it
/// (<c>value-outside-enum</c>) and the values its divergence names, as JSON (E2.9, E2.10).
/// </summary>
public sealed record DepartureCause(string Rule, ValueList<string> Values);
