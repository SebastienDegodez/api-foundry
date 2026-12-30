namespace Foundry.Domain.Design;

/// <summary>What is asked of an answer, and whether the one designed already names the field of the call: a scalar is designed under its name, so that a dictionary gives it.</summary>
public sealed record GraphQlAnswer(GraphQlSelection Selection, bool Named);
