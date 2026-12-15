namespace Foundry.Domain.Design;

/// <summary>A dispatcher of Microcks as APIMetadata writes it: its kind (<c>FALLBACK</c>, <c>JSON_BODY</c>, <c>JS</c>) and its rules.</summary>
public sealed record MicrocksDispatcher(string Kind, string Rules);
