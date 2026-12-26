using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The partner companies that read an API as long as it is not deleted (A2.9), and those the person who decides was told of.</summary>
/// <param name="Reading">The companies, by name; none for an API private to its team, or that no team owns, which no partner reads.</param>
/// <param name="Told">The slugs the person read and confirmed.</param>
public sealed record OutsideReaders(IReadOnlyList<NamedPartner> Reading, IReadOnlyCollection<string> Told)
{
    /// <summary>
    /// Refuses, with <see cref="ApiReadByPartnersException"/> which names them all, as long as one of them was not told: a company the API was
    /// opened to since the person read is told before it loses the API, or reads it again.
    /// </summary>
    internal void RequireTold(ApiDeletionChange change)
    {
        if (Reading.Any(partner => !Told.Contains(partner.Company.Value)))
        {
            throw new ApiReadByPartnersException(change, Reading);
        }
    }
}
