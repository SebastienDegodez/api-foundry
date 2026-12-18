using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// A date until which a version stays served, fixed or moved (FR-305, Q4): the new date and the one it replaces, none when
/// it is the first one fixed for that version.
/// </summary>
public sealed record ServiceEndChange(ServiceEnd End, DateOnly? Previous)
{
    /// <summary>The new date until which the version stays served.</summary>
    public DateOnly Until => End.Until;

    /// <summary>Whether this change fixes the date of this version.</summary>
    public bool Concerns(ApiVersion version) => End.Version == version;
}
