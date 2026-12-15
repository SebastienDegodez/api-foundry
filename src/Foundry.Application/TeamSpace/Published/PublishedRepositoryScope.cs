using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>What an administrator bound to a team space (E1.1): one repository or every repository of an owner (<c>payments/*</c>), on a forge.</summary>
public sealed record PublishedRepositoryScope(Forge Forge, string Pattern);
