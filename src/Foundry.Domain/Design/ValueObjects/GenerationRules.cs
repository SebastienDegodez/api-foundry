namespace Foundry.Domain.Design;

/// <summary>What a generation follows besides the sources of its values: how a composite value is put together, and how many examples it may design.</summary>
internal sealed record GenerationRules(CompositionRules Composition, ExampleBudget Budget);
