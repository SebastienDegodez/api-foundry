namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>The reference contracts, linked from tests/Resources into the output folder (never copied into the
/// repository).</summary>
internal static class ContractReferences
{
    public const string OrderApi = "order-api-1.3-compatibility";
    public const string OrderApiCorrection = "order-api-1.3-correction";
    public const string ShippingApi = "shipping-api-1.3.0-compatibility";

    public static string Read(string dataset, string file) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractCompatibility", "reference", dataset, file));
}
