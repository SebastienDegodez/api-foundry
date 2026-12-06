using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of <see cref="ExportDeliveryQuery"/>: the archive's name, the checked files at their repository paths and
/// their archive. Holds its own copy of the archive's bytes and hands out copies.
/// </summary>
public sealed record DeliveryExportViewModel
{
    private readonly byte[] archive;

    public DeliveryExportViewModel(ArchiveName archiveName, ValueList<ProposedFile> files, byte[] archive)
    {
        ArchiveName = archiveName;
        Files = files;
        this.archive = (byte[])archive.Clone();
    }

    public ArchiveName ArchiveName { get; }

    public ValueList<ProposedFile> Files { get; }

    /// <summary>A copy of the archive's bytes.</summary>
    public byte[] Archive() => (byte[])archive.Clone();
}
