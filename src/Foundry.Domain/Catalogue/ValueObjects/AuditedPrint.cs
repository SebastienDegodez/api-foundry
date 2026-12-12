namespace Foundry.Domain.Catalogue;

/// <summary>
/// The print of the contract a successful audit read (FR-102), as Contract governance gave it: the pass audits the
/// contract again only when its print is another one.
/// </summary>
public sealed record AuditedPrint(string Digest);
