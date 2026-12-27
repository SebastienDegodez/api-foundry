namespace Foundry.Domain.Catalogue;

/// <summary>What a decision does: it deletes this API, every version of its name included, or restores it.</summary>
public sealed record ApiDeletionChange(ApiDeletionStep Step, DecidedApi Api);
