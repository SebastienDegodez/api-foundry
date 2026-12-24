using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>What the import of a partner company reads before it decides (FR-603): what the file says, and which issuers may federate a partner.</summary>
public interface IPartnerImportSources
{
    /// <summary>What the file says, or its refusal (<see cref="IPartnerCompanyFilesGateway.Read"/>).</summary>
    PartnerCompanyExport Read(ReadOnlyMemory<byte> file);

    /// <summary>The rules of the declaration (<see cref="IPartnerIssuerSettings.Rules"/>).</summary>
    PartnerDeclarationRules Rules();
}
