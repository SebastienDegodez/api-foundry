namespace Foundry.Domain.Design;

/// <summary>What was not read, by kind (<c>scenario</c>, <c>pattern</c>, <c>match</c>), and how many.</summary>
public sealed record WorkflowOmission(string Kind, int Count);
