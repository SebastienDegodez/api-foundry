using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Reqnroll;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// A workflow leaves only when it passes the checks of E1.10 (E3.3): one they refuse once previewed is never downloaded,
/// driven through the bindings of scenario-workflows.feature.
/// </summary>
public sealed class DownloadScenarioWorkflowTests
{
    [Fact]
    public async Task AWorkflowTheChecksRefuseIsNeverDownloaded()
    {
        ScenarioWorkflowsSteps claire = new();
        claire.OrderApi(Table(["opération", "operationId", "succès", "exemples", "links"],
            ["POST /orders", "createOrder", "201", "commande-creee", "payOrder orderId=$response.body#/id ; getOrder orderId=$response.body#/id"],
            ["POST /orders/{orderId}/payments", "payOrder", "201", "paiement-accepte", "getPayment paymentId=$response.body#/id"],
            ["GET /orders/{orderId}", "getOrder", "200", "commande-en-attente, autre-commande, commande-payee", ""],
            ["GET /payments/{paymentId}", "getPayment", "200", "paiement-lu", ""]));
        claire.Creation("commande-creee", "ORD-104233", "CREATED");
        claire.Payment("paiement-accepte", "ORD-104233", "PAY-5531");
        claire.Readings("commande-en-attente", "ORD-104233", "CREATED", "autre-commande", "ORD-999999", "PAID",
            "commande-payee", "ORD-104233", "PAID");
        claire.PaymentReading("paiement-lu", "PAY-5531");
        claire.Statuses("CREATED, PAID, CANCELLED");
        claire.Patterns(Table(["motif", "opération"],
            ["Claire crée une commande", "POST /orders"],
            ["Claire paie la commande", "POST /orders/{orderId}/payments"],
            ["Claire relit la commande au statut {status}", "GET /orders/{orderId}"],
            ["Claire relit le paiement", "GET /payments/{paymentId}"]));
        claire.Scenario("features/order-flow.feature", "Payer une commande", Table(["Claire crée une commande"],
            ["Claire paie la commande"], ["Claire relit la commande au statut PAID"], ["Claire relit le paiement"]));
        await claire.Build();
        Assert.Null(claire.Refusal);
        await claire.DownloadPreviewed("Payer une commande");
        Assert.Null(claire.Refusal);

        claire.TheChecksFind(DeliveryCheck.ArazzoValid,
            new CheckFinding(FindingReason.SchemaViolation, "payer-une-commande.arazzo.yaml", "unknown property"));
        await claire.DownloadPreviewed("Payer une commande");

        Assert.IsType<DeliveryBlockedException>(claire.Refusal);
    }

    private static DataTable Table(string[] header, params string[][] rows)
    {
        DataTable table = new(header);
        foreach (string[] row in rows)
        {
            table.AddRow(row);
        }

        return table;
    }
}
