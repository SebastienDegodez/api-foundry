using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The addresses an agent reads, from the root of the portal (FR-201, FR-202): the Markdown of an API and that of one of its
/// operations, as the entry point serves them. A name is escaped whole, as one segment of a path: no text of a contract can
/// end the address, open another one or close the link that carries it.
/// </summary>
internal static class ContextAddress
{
    private const string Apis = "/api/portal/apis/";

    /// <summary>« /api/portal/apis/acme-payments/context.md ».</summary>
    public static string Of(ApiName api) => Apis + Segment(api.Value) + "/context.md";

    /// <summary>« /api/portal/apis/acme-payments/operations/refunds.create/context.md ».</summary>
    public static string Of(ApiName api, string operation) => Apis + Segment(api.Value) + "/operations/" + Segment(operation) + "/context.md";

    /// <summary>
    /// « /api/portal/apis/orders-events/context.md?operation=SUBSCRIBE%20orders%2Fcreated »: an operation of an Events API is a value of the
    /// query, as nearly every channel holds a slash, which many proxies refuse in a path.
    /// </summary>
    public static string OfChannel(ApiName api, string operation) => Of(api) + "?operation=" + Segment(operation);

    /// <summary>« /api/portal/apis/acme-payments/guides.md?title=01-premier-remboursement.md »: a guide by its file, which no other guide of the API has.</summary>
    public static string OfGuide(ApiName api, string file) => Apis + Segment(api.Value) + "/guides.md?title=" + Segment(file);

    /// <summary>« /api/portal/apis/acme-payments/contract », the contract in force as a file.</summary>
    public static string OfContract(ApiName api) => Apis + Segment(api.Value) + "/contract";

    private static string Segment(string name) => Uri.EscapeDataString(name);
}
