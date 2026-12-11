using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// The outlines of the reference contracts of the audit, as the <c>IContractOutlines</c> gateway reads them from
/// <c>reference/order-api-1.3-audit/order-api.yaml</c> and <c>reference/payment-api-2.1-audit/payment-api.yaml</c> (the
/// <c>YamlContractOutlinesTests</c> prove the gateway reads the same operations, responses, references and names at the same
/// lines; the declared pointers are those the rules look up).
/// </summary>
internal static class AuditedContracts
{
    public const string OrderApi = "contrat Order API 1.3 avec quatre défauts";
    public const string PaymentApi = "contrat Payment API 2.1 sans défaut";
    public const string ClaimsApi = "contrat Claims API 0.9 dont une opération n'a aucun schéma de sécurité";
    public const string CustomerAccounts = "contrat Customer Accounts 1.0 dont la lecture par SIREN ne déclare pas de 404";
    public const string Pastry = "contrat API Pastry 2.0 dont la mise à jour d'une pâtisserie ne déclare pas de 400";
    public const string ScopedClaims = "contrat Claims and Contracts 1.0 dont GET /claims est sous OAuth2 à scopes";
    public const string UnscopedClaims = "contrat Claims and Contracts 1.0 dont GET /claims est sous un jeton sans scope";
    public const string DeclaredClaims = "contrat Claims and Contracts 1.0 qui déclare ses erreurs attendues";

    public static readonly Site PostOrders = Site.Operation(new OperationKey("POST /orders"));
    public static readonly Site GetOrder = Site.Operation(new OperationKey("GET /orders/{orderId}"));
    public static readonly Site GetShipments = Site.Operation(new OperationKey("GET /shipments"));
    public static readonly Site GetPayment = Site.Operation(new OperationKey("GET /payments/{paymentId}"));

    /// <summary>Order API 1.3: an unresolved reference, no 4xx, no example, orderId / order_id.</summary>
    public static ContractOutline OrderApiOutline()
    {
        var operations = new OperationOutlines(
        [
            Operation(PostOrders, 8, Response("201", ResponseBody.WithExample)),
            Operation(GetOrder, 35, Response("200", ResponseBody.WithoutExample), Response("404", ResponseBody.None)),
            Operation(GetShipments, 53, Response("200", ResponseBody.WithExample), Response("400", ResponseBody.None)),
        ]);
        var references = new ContractReferences(
            [
                new Reference("#/components/schemas/Adress", Location.Of(PostOrders, 20)),
                new Reference("#/components/schemas/Order", Location.Of(PostOrders, 27)),
                new Reference("#/components/schemas/Order", Location.Of(GetOrder, 49)),
                new Reference("#/components/schemas/Shipment", Location.Of(GetShipments, 69)),
            ],
            ["#/components", "#/components/schemas", "#/components/schemas/Address", "#/components/schemas/Order", "#/components/schemas/Shipment"]);
        var names = new PropertyNames(
        [
            Name("customerId", PostOrders, 17),
            Name("shippingAddress", PostOrders, 19),
            Name("orderId", GetOrder, 38),
            Name("order_id", GetShipments, 56),
            Name("street", Component("Address"), 82),
            Name("city", Component("Address"), 84),
            Name("orderId", Component("Order"), 89),
            Name("customerId", Component("Order"), 91),
            Name("status", Component("Order"), 93),
            Name("carrier", Component("Shipment"), 98),
            Name("trackingCode", Component("Shipment"), 100),
        ]);
        return new ContractOutline(ApiIdentity.Of("Order API", "1.3"), new OutlineBody(operations, new ContractTerms(references, names)));
    }

    /// <summary>Payment API 2.1: no defect.</summary>
    public static ContractOutline PaymentApiOutline()
    {
        var operations = new OperationOutlines([Operation(GetPayment, 8, Response("200", ResponseBody.WithExample), Response("404", ResponseBody.None))]);
        var references = new ContractReferences(
            [new Reference("#/components/schemas/Payment", Location.Of(GetPayment, 22))],
            ["#/components", "#/components/schemas", "#/components/schemas/Payment"]);
        var names = new PropertyNames([Name("paymentId", GetPayment, 11), Name("paymentId", Component("Payment"), 35), Name("amount", Component("Payment"), 37)]);
        return new ContractOutline(ApiIdentity.Of("Payment API", "2.1"), new OutlineBody(operations, new ContractTerms(references, names)));
    }

    /// <summary>Claims API 0.9: GET /claims/{claimId} declares no security scheme, and no security requirement applies to it.</summary>
    public static ContractOutline ClaimsApiOutline()
    {
        var getClaim = Site.Operation(new OperationKey("GET /claims/{claimId}"));
        var operations = new OperationOutlines(
        [
            new OperationOutline(
                Location.Of(getClaim, 8),
                new OperationDeclaration(
                    new DeclaredResponses([Response("200", ResponseBody.WithExample), Response("403", ResponseBody.None), Response("404", ResponseBody.None)]),
                    new OperationTraits([OperationTrait.Unsecured]))),
        ]);
        return new ContractOutline(
            ApiIdentity.Of("Claims API", "0.9"),
            new OutlineBody(operations, new ContractTerms(new ContractReferences([], []), new PropertyNames([Name("claimId", getClaim, 11)]))));
    }

    /// <summary>Customer Accounts 1.0: GET /customers/by-siren/{siren} names its customer in the path and declares 200 and 400 only.</summary>
    public static ContractOutline CustomerAccountsOutline() =>
        Outlined("Customer Accounts", "1.0", Traited("GET /customers/by-siren/{siren}", [OperationTrait.Unsecured, OperationTrait.IdentifiedResource], "200", "400"));

    /// <summary>API Pastry 2.0: PATCH /pastry/{name} takes a body whose fields are required, and declares 200 and 404 only.</summary>
    public static ContractOutline PastryOutline() =>
        Outlined(
            "API Pastry",
            "2.0",
            Traited("PATCH /pastry/{name}", [OperationTrait.Unsecured, OperationTrait.IdentifiedResource, OperationTrait.ChangesState, OperationTrait.ConstrainedBody], "200", "404"));

    /// <summary>Claims and Contracts 1.0: GET /claims under a security requirement, with scopes or not, declaring 200 only.</summary>
    public static ContractOutline SecuredClaimsOutline(bool scoped) =>
        Outlined(
            "Claims and Contracts",
            "1.0",
            Traited("GET /claims", scoped ? [OperationTrait.Authenticated, OperationTrait.ScopedAuthorization] : [OperationTrait.Authenticated], "200"));

    /// <summary>
    /// Claims and Contracts 1.0 without security: GET /customers/{customerId}/open-items declares its 404, GET /status has no
    /// path parameter and no body.
    /// </summary>
    public static ContractOutline DeclaredClaimsOutline() =>
        Outlined(
            "Claims and Contracts",
            "1.0",
            Traited("GET /customers/{customerId}/open-items", [OperationTrait.Unsecured, OperationTrait.IdentifiedResource], "200", "404"),
            Traited("GET /status", [OperationTrait.Unsecured], "200"));

    private static ContractOutline Outlined(string name, string version, params OperationOutline[] operations) =>
        new(ApiIdentity.Of(name, version), new OutlineBody(new OperationOutlines([.. operations]), new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

    private static OperationOutline Traited(string operation, IEnumerable<OperationTrait> traits, params string[] statuses) =>
        new(
            Location.Of(Site.Operation(new OperationKey(operation)), 8),
            new OperationDeclaration(new DeclaredResponses([.. statuses.Select(status => Response(status, ResponseBody.None))]), new OperationTraits(traits)));

    private static OperationOutline Operation(Site site, int line, params DeclaredResponse[] responses) =>
        new(Location.Of(site, line), new DeclaredResponses([.. responses]));

    private static DeclaredResponse Response(string status, ResponseBody body) => new(status, body);

    private static PropertyName Name(string spelling, Site site, int line) => new(spelling, Location.Of(site, line));

    private static Site Component(string schema) => Site.Component("#/components/schemas/" + schema);
}
