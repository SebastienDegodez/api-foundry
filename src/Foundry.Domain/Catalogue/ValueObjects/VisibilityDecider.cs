using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Who decided the visibility of an API: the person, by the name of their identity, and the owner team they decided for.</summary>
public sealed record VisibilityDecider(string Person, TeamSpaceId Team);
