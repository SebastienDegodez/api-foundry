using System.Globalization;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Catalogue;

/// <summary>
/// <c>GET /api/portal/apis/{name}/contract-text?from=&amp;containing=</c>: a part of the text of the contract in force of an API, without its
/// comments, for the tool get_contract_text of API Foundry MCP (FR-204): from a line, or around the first one that contains a word. An argument
/// an agent leaves out arrives empty: it asks nothing.
/// </summary>
internal static class ContractTextEndpoints
{
    private const string From = "from";

    public static RouteGroupBuilder MapContractText(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/contract-text", async (string name, [FromQuery(Name = From)] string? from, string? containing, ReadContractTextUseCase read, CancellationToken cancellationToken) =>
            ContractTextView.Of(await read.HandleAsync(new ReadContractTextQuery(new ApiName(name), new ExcerptAsked(LineOf(from), containing is "" ? null : containing)), cancellationToken)));
        return api;
    }

    /// <summary>The line asked; refused when it is no line of a text.</summary>
    private static int? LineOf(string? asked) => asked switch
    {
        null or "" => null,
        _ when int.TryParse(asked, NumberStyles.None, CultureInfo.InvariantCulture, out var line) && line > 0 => line,
        _ => throw new MalformedRequestException(From),
    };
}
