namespace Foundry.Domain.Catalogue;

/// <summary>The name of a service as the traffic names its calls: its client span, else its <c>Foundry-Caller</c> header (FR-303).</summary>
public sealed record ServiceName(string Text);
