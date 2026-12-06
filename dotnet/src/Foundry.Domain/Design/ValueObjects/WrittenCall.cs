namespace Foundry.Domain.Design;

/// <summary>The operation a written step calls and what it exchanges with it.</summary>
public sealed record WrittenCall(WrittenOperation Operation, WrittenExchange Exchange);
