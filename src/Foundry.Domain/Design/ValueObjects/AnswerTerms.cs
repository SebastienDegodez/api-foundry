namespace Foundry.Domain.Design;

/// <summary>What the success response of an operation declares: the enumerated properties of its body and its <c>links</c>.</summary>
public sealed record AnswerTerms(EnumeratedFields Fields, ContractLinks Links);
