using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.PartnerContent;

/// <summary>
/// The Markdown of an operation at the « Portail partenaires » beyond partner-content.feature (FR-607, FR-104, FR-201), as the
/// page writes it: an operation without fields nor verified example says it has none; an operation named by its key writes
/// it once; an error example whose status Foundry does not know is « erreur », and a review whose day Foundry does not know is
/// attributed to the owner team without a day.
/// </summary>
public sealed class PartnerOperationMarkdownTest
{
    private static readonly DateTimeOffset Pass = new(2027, 1, 6, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void An_operation_without_field_nor_example_says_it_has_none()
    {
        var page = new PartnerOperationViewModel("acme-payments", "2.3.0", Pass, "GET /refunds", "GET /refunds", null, [], []);

        Assert.EndsWith("""
            ## Opération

            Texte du contrat :

            ```text
            GET /refunds
            ```

            ## Champs

            Cette opération n'attend ni paramètre ni corps de requête.

            ## Exemples vérifiés

            Aucun exemple vérifié pour cette opération.

            """, Write(page), StringComparison.Ordinal);
    }

    [Fact]
    public void An_error_example_without_status_nor_review_day_is_an_error_reviewed_by_the_owner_team()
    {
        var page = new PartnerOperationViewModel("acme-payments", "2.3.0", Pass, "refunds.create", "POST /refunds", "remboursements", [],
            [new PartnerExampleViewModel("devise-inconnue", "error", null, "declared-error", null)]);

        Assert.EndsWith("""
            ## Exemples vérifiés

            Texte du contrat :

            ```text
            devise-inconnue
            erreur
            technique : erreur déclarée
            relu par l'équipe propriétaire
            ```

            """, Write(page), StringComparison.Ordinal);
    }

    private static string Write(PartnerOperationViewModel page) =>
        new WritePartnerOperationContextUseCase(new MessagesOperationContextWording()).Handle(new WritePartnerOperationContextQuery(page, Language.French));
}
