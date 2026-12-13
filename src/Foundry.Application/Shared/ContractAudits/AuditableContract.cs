using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>A contract a team space may audit: its source (<c>microcks</c>, <c>git</c>), its artifact, its text and the owner of its API.</summary>
public sealed record AuditableContract(string Source, string Artifact, string Content, ApiOwner Owner);
