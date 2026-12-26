using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What a decision does: it deletes the API of this name, every version included, or restores it.</summary>
public sealed record ApiDeletionChange(ApiDeletionStep Step, ApiName Api);
