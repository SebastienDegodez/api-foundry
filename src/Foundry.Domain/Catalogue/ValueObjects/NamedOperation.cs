using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An operation a contract gives, by its verb and path, with its <c>operationId</c> when it gives one (FR-301).</summary>
public sealed record NamedOperation(OperationKey Key, OperationId? Id)
{
    /// <summary>How a person reads it: its <c>operationId</c>, else its verb and path.</summary>
    public string Name() => Id?.Text ?? Key.Value;
}
