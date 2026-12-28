namespace Foundry.Domain.ClientGeneration;

/// <summary>The list of the languages an instance offers its typed clients in names none (FR-410): it would offer no client at all.</summary>
public sealed class NoLanguageOfferedException() : Exception("NoLanguageOffered");
