namespace Foundry.Domain.Contract;

/// <summary>A field taken out of its object's <c>required</c> list, since the traffic leaves it out (E2.10, E1.15).</summary>
public sealed record RequiredRelease(DepartedField Field) : IContractEdit;
