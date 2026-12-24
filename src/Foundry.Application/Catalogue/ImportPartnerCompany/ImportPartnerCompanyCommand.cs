using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: an administrator of the instance declares a partner company from the file it was exported to, and proposes the openings
/// of the file to the teams that own the APIs (FR-601, FR-603), by one traced decision; the file as it was sent, the identifier
/// given by the entry point and their name.
/// </summary>
public sealed record ImportPartnerCompanyCommand(PartnerDeclarationId Id, ReadOnlyMemory<byte> File, PartnerDecider By);
