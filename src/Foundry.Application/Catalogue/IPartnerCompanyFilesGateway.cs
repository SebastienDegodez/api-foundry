using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the file of an exported partner company (FR-601, FR-603), a versioned document (<c>schemas/partner-company.v1.json</c>).
/// It carries the e-mail address of a person: Foundry hands it over and reads it, and neither keeps nor logs it.
/// </summary>
public interface IPartnerCompanyFilesGateway
{
    /// <summary>The largest file read, in KiB: thousands of openings take less.</summary>
    const int LargestKibibytes = 256;

    /// <summary>The file that says this.</summary>
    string Write(PartnerCompanyExport exported);

    /// <summary>
    /// What this file says, taken for no more than what anyone could have typed: refused with
    /// <see cref="PartnerFileTooLargeException"/>, <see cref="PartnerFileVersionUnknownException"/> or
    /// <see cref="PartnerFileUnreadableException"/>, and, for a value a declaration refuses, as the declaration refuses it.
    /// </summary>
    PartnerCompanyExport Read(ReadOnlyMemory<byte> file);
}
