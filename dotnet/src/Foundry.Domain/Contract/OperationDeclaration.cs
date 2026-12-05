namespace Foundry.Domain.Contract;

/// <summary>What an operation declares: its responses and its traits (E1.9, E1.18).</summary>
public sealed record OperationDeclaration(DeclaredResponses Responses, OperationTraits Traits);
