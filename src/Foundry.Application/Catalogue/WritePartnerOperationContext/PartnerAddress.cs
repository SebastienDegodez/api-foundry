using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The address of the Markdown of an operation at the « Portail partenaires » (Q1):
/// <c>/api/partner/apis/{name}/operations/{operationId}.md</c>, each name escaped as one segment.
/// </summary>
internal static class PartnerAddress
{
    private const string Apis = "/api/partner/apis/";

    public static string Of(ApiName api, string operation) => Apis + Uri.EscapeDataString(api.Value) + "/operations/" + Uri.EscapeDataString(operation) + ".md";
}
