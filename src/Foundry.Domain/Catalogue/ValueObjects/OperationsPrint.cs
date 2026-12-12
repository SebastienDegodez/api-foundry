namespace Foundry.Domain.Catalogue;

/// <summary>
/// The print of the operations of one version of a contract (FR-301, NFR-03): its <c>ShapePrint</c>, as Contract governance
/// gives it; empty when its shape could not be read.
/// </summary>
public sealed record OperationsPrint(string Digest);
