using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>Published language: a contract found for a team space, its source (<c>microcks</c>, <c>git</c>), artifact, text and owner.</summary>
public sealed record PublishedTeamContract(string Source, string Artifact, string Content, ApiOwner Owner);
