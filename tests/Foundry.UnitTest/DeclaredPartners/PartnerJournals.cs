using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>What a test writes of the journal of the partner companies: a declaration under its identifier, as the use case records it.</summary>
internal static class PartnerJournals
{
    public static Task RecordAsync(this IPartnerCompanyJournalGateway journal, PartnerDeclarationId id, PartnerDeclaration declaration, CancellationToken cancellationToken) =>
        journal.RecordAsync(new OrdinaryPartnerCompanyDecision(PartnerCompanyChange.Declaring(declaration.Declared), new PartnerSignature(id, declaration.Trace!)), cancellationToken);
}
