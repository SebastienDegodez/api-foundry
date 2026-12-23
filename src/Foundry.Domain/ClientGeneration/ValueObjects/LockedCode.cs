namespace Foundry.Domain.ClientGeneration;

/// <summary>What the generation a lock of Kiota fixes wrote (FR-405): the language of the code, and the filters of its operations.</summary>
public sealed record LockedCode(LockedLanguage Language, GenerationFilters Filters);
