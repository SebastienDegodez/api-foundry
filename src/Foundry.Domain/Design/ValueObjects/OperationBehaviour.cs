namespace Foundry.Domain.Design;

/// <summary>What an operation answers when it succeeds, and its named examples.</summary>
public sealed record OperationBehaviour(OperationAnswer Answer, NamedExamples Examples);
