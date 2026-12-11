namespace Foundry.Domain.Catalogue;

/// <summary>The print of the shape of one version of a contract, as Contract governance computes it (FR-301, NFR-03); empty when its shape could not be read.</summary>
public sealed record ContractPrint(string Text);
