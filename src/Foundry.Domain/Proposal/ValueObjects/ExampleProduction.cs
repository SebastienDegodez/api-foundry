namespace Foundry.Domain.Proposal;

/// <summary>How an example was made: its technique, as text (<c>boundary-values</c>), and the kinds of origin of its values.</summary>
public sealed record ExampleProduction(string Technique, ValueOrigins Origins);
