using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>An organisation as an administrator typed it: its name and its identifier.</summary>
public sealed record TypedForgeOrganisation(string? Name, string? Identifier)
{
    /// <summary>The organisation, once both are read; refused with <see cref="ForgeOrganisationIdUnreadableException"/> or <see cref="ForgeOrganisationNameUnreadableException"/>.</summary>
    internal ForgeOrganisation Read() => new(
        ForgeOrganisationId.Read(Identifier) ?? throw new ForgeOrganisationIdUnreadableException(),
        ForgeOrganisationName.Named(Name) ?? throw new ForgeOrganisationNameUnreadableException());
}
