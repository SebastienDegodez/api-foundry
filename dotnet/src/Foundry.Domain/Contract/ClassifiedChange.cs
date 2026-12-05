namespace Foundry.Domain.Contract;

/// <summary>One change a person reads, with its verdict by <c>diff.classifier v1</c> (E1.14).</summary>
public sealed record ClassifiedChange(ContractChange Change, ChangeVerdict Verdict);
