namespace Foundry.Domain.Catalogue;

/// <summary>How an example was made, and who endorsed it.</summary>
public sealed record ExampleTrace(ExampleMaking Making, ExampleEndorsement Endorsement);
