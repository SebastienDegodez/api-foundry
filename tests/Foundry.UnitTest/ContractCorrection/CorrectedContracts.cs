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

    public const int ReferenceLine = 24;
    public const int PostLine = 10;
    public const int LastResponseLine = 36;

    /// <summary>A contract of Microcks whose defects Foundry cannot all correct.</summary>
    public const string ParcelApi = "contrat Order API 1.3 dont la référence Parcel n'a pas de voisin";

    public static readonly Site PostOrders = Site.Operation(new OperationKey("POST /orders"));
    private static readonly Site GetShipments = Site.Operation(new OperationKey("GET /shipments"));
    private static readonly Site GetOrder = Site.Operation(new OperationKey("GET /orders/{orderId}"));

    /// <summary>The reference contract: both defects.</summary>
    public static string WithBothDefects() => Compatibility.ContractReferences.Read(Compatibility.ContractReferences.OrderApiCorrection, "openapi.yaml");

    /// <summary>The corrected version of every variant.</summary>
    public static string Corrected() => Compatibility.ContractReferences.Read(Compatibility.ContractReferences.OrderApiCorrection, "openapi.corrected.yaml");

    /// <summary>Only the reference is wrong: <c>POST /orders</c> declares its 400.</summary>
    public static string WithTheReferenceOnly() => Replaced(Corrected(), Address, Adress);

    /// <summary>Only <c>POST /orders</c> lacks a 4xx: the reference is right.</summary>
    public static string WithoutErrorResponse() => Replaced(WithBothDefects(), Adress, Address);

    /// <summary>The reference contract with two comment lines added on top.</summary>
    public static string Shifted() => "# Moved by a later commit.\n# Every line is now two lines further.\n" + WithBothDefects();

    /// <summary>
    /// The outline of <see cref="ParcelApi"/>: a reference no schema is close to, <c>POST /orders</c> without 4xx, no
    /// example, <c>orderId</c> / <c>order_id</c>.
    /// </summary>
    public static ContractOutline Parcel()
    {
        var operations = new OperationOutlines(
        [
            new OperationOutline(Location.Of(PostOrders, 8), new DeclaredResponses([new("201", ResponseBody.WithoutExample)])),
            new OperationOutline(Location.Of(GetShipments, 30), new DeclaredResponses([new("200", ResponseBody.WithoutExample), new("400", ResponseBody.None)])),
        ]);
        var references = new ContractReferences(
            [Written("#/components/schemas/Parcel", PostOrders, 20)],
            ["#/components", "#/components/schemas", Address, "#/components/schemas/Order"]);
        var names = new PropertyNames([new PropertyName("orderId", Location.Of(PostOrders, 15)), new PropertyName("order_id", Location.Of(GetShipments, 33))]);
        return new ContractOutline(OrderApi, new OutlineBody(operations, new ContractTerms(references, names)));
    }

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

    private static string Replaced(string content, string from, string to)
    {
        var lines = PlainText.Lines(content).ToArray();
        lines[ReferenceLine - 1] = lines[ReferenceLine - 1].Replace(from, to, StringComparison.Ordinal);
        return string.Join('\n', lines);
    }

    private static Reference Written(string target, Site site, int line) => new(target, Location.Of(site, line));
}
