using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Compatibility = Foundry.UnitTest.ContractCompatibility;

namespace Foundry.UnitTest.ContractCorrection;

/// <summary>
/// Ports CorrectedContracts.java: the reference contract of the correction,
/// <c>reference/order-api-1.3-correction/openapi.yaml</c> (75 commented lines, an extension <c>x-microcks-operation</c>,
/// four <c>$ref</c> to <c>common.yaml</c>, the reference <c>#/components/schemas/Adress</c> at line 24 and
/// <c>POST /orders</c> without 4xx response), and its outline as the <c>IContractOutlines</c> gateway reads it (the
/// infrastructure tests prove the same operations and references at the same lines). Only what the bound steps use.
/// </summary>
internal static class CorrectedContracts
{
    public const string Adress = "#/components/schemas/Adress";
    public const string Address = "#/components/schemas/Address";

    public static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    private const int ReferenceLine = 24;
    private const int PostLine = 10;

    private static readonly Site PostOrders = Site.Operation(new OperationKey("POST /orders"));
    private static readonly Site GetOrder = Site.Operation(new OperationKey("GET /orders/{orderId}"));

    /// <summary>The reference contract: both defects.</summary>
    public static string WithBothDefects() => Compatibility.ContractReferences.Read(Compatibility.ContractReferences.OrderApiCorrection, "openapi.yaml");

    /// <summary>The corrected version of every variant.</summary>
    public static string Corrected() => Compatibility.ContractReferences.Read(Compatibility.ContractReferences.OrderApiCorrection, "openapi.corrected.yaml");

    /// <summary>The outline of a variant: its lines shifted by <paramref name="shift"/>, the reference of line 24 as written, and whether POST /orders declares its 400.</summary>
    public static ContractOutline Outline(int shift, string written, bool declares400)
    {
        var moved = declares400 ? 2 : 0;
        var created = new List<DeclaredResponse> { new("201", ResponseBody.WithExample) };
        if (declares400)
        {
            created.Add(new DeclaredResponse("400", ResponseBody.None));
        }
        var operations = new OperationOutlines(
        [
            new OperationOutline(Location.Of(PostOrders, PostLine + shift), new DeclaredResponses([.. created])),
            new OperationOutline(
                Location.Of(GetOrder, 38 + moved + shift),
                new DeclaredResponses([new("200", ResponseBody.WithExample), new("404", ResponseBody.None), new("410", ResponseBody.None)])),
        ]);
        var references = new ContractReferences(
            [
                Written("common.yaml#/components/schemas/CustomerId", PostOrders, 22 + shift),
                Written(written, PostOrders, ReferenceLine + shift),
                Written("#/components/schemas/Order", PostOrders, 31 + shift),
                Written("common.yaml#/components/parameters/OrderId", GetOrder, 41 + moved + shift),
                Written("#/components/schemas/Order", GetOrder, 48 + moved + shift),
                Written("common.yaml#/components/responses/NotFound", GetOrder, 55 + moved + shift),
                Written("common.yaml#/components/responses/Gone", GetOrder, 58 + moved + shift),
            ],
            ["#/components", "#/components/schemas", Address, Address + "/properties", "#/components/schemas/Order", "#/components/schemas/Order/properties"]);
        return new ContractOutline(OrderApi, new OutlineBody(operations, new ContractTerms(references, new PropertyNames([]))));
    }

    private static Reference Written(string target, Site site, int line) => new(target, Location.Of(site, line));
}
