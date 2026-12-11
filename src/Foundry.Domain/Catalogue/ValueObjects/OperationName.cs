using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// An operation of a comparison (FR-301): its verb and path (<c>POST /refunds</c>), as <c>diff.classifier v1</c> names
/// it, and its <c>operationId</c> (<c>refunds.create</c>) when a contract gives one.
/// </summary>
public sealed record OperationName(OperationKey Key, OperationId? Identifier)
{
    /// <summary>Its <c>operationId</c>, or its verb and path when it has none.</summary>
    public string Shown() => Identifier?.Text ?? Key.Value;
}
