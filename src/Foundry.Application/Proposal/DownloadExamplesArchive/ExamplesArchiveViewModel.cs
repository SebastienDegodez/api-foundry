using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Read model of the examples archive: its name, its entries in snapshot order and its content.</summary>
public sealed record ExamplesArchiveViewModel(ArchiveName ArchiveName, ValueList<string> Entries, ReadOnlyMemory<byte> Content);
