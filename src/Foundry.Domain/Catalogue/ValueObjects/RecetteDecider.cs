using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Who decided the recette address of an API: the person, by the name of their identity, and the owner team they decided for.</summary>
public sealed record RecetteDecider(string Person, TeamSpaceId Team);
