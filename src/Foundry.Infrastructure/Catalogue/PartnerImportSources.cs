using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>What the import of a partner company reads before it decides (FR-603): it forwards to the file and to the settings, and decides nothing.</summary>
internal sealed class PartnerImportSources(IPartnerIssuerSettings issuers, IPartnerCompanyFilesGateway files) : IPartnerImportSources
{
    public PartnerCompanyExport Read(ReadOnlyMemory<byte> file) => files.Read(file);

    public PartnerDeclarationRules Rules() => issuers.Rules();
}
