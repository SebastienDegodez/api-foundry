using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the import of a partner company (FR-601): its name, and the APIs its file names, in the order of the file: those
/// that await the confirmation of their owner team, those it decided already (its answer came first, or the company took back what a
/// setting gave it), those in the catalogue that no team owns, whom nobody could confirm, and those
/// the catalogue does not hold for the administrator, absent or private alike (A5.2, NFR-A02); then how many the file counted
/// without naming them, which only their owner team can open again.
/// </summary>
public sealed record PartnerCompanyImportViewModel(
    string Name, IReadOnlyList<ApiName> Awaiting, IReadOnlyList<ApiName> Decided, IReadOnlyList<ApiName> WithoutOwner, IReadOnlyList<ApiName> NotFound, int Unnamed);
