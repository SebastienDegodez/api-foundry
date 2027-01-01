using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// The evolutions of contracts the agents propose (FR-204): <c>POST /api/portal/agents/contract-evolutions</c>, for the tool
/// propose_contract_change of API Foundry MCP, keeps one in review for the team that owns the API, and answers nothing of that team;
/// <c>GET /api/contract-evolutions</c> lists to that team those of the APIs it owns.
/// </summary>
internal static class ContractEvolutionEndpoints
{
    public static RouteGroupBuilder MapContractEvolutions(this RouteGroupBuilder api)
    {
        api.MapPost("/portal/agents/contract-evolutions", async (ContractEvolutionRequest asked, HttpContext context, CallerTeamSpace caller, ProposeContractEvolutionUseCase propose, IHostApplicationLifetime lifetime) =>
        {
            asked.HoldEdits();
            var agent = McpAgents.NamedIn(context) ?? throw new AgentNotRecognisedException();
            var author = new EvolutionAuthor(caller.Of(context), new ProposingAgent(CallerName.Of(context).Name, agent.Client.Id));
            var command = new ProposeContractEvolutionCommand(author, asked.ApiAsked(), asked.Request());
            await propose.HandleAsync(command, lifetime.ApplicationStopping);
            return new ProposedEvolutionView(command.Id.Value, command.Api.Value, "inReview");
        }).WithMetadata(new LongText("reason", ContractEvolutionRequest.LongestReason), new LongText("edits", ContractEvolutionRequest.LongestPassage));
        api.MapGet("/contract-evolutions", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListContractEvolutionsUseCase list, CancellationToken cancellation) =>
            paging.Of(ContractEvolutionListView.Of(await list.HandleAsync(new ListContractEvolutionsQuery(caller.Of(context)), cancellation)), answer => answer.Evolutions, (answer, rows) => answer with { Evolutions = rows }));
        return api;
    }
}

/// <summary>What an agent proposes: the API, why, and each passage of its contract with what replaces it.</summary>
internal sealed record ContractEvolutionRequest(string Api, string Reason, IReadOnlyList<ContractEditRequest?>? Edits)
{
    public const int LongestReason = 1_000;
    public const int LongestPassage = 20_000;
    private const int MostEdits = 20;

    public ApiName ApiAsked() => string.IsNullOrWhiteSpace(Api) ? throw new MalformedRequestException("api") : new ApiName(Api);

    /// <summary>More edits than <see cref="MostEdits"/> are refused as any list beyond its size, before anything else and whoever asks.</summary>
    public void HoldEdits()
    {
        if (Edits?.Count > MostEdits)
        {
            throw new ReceivedTooLongException(ReceivedTooLongException.List, "edits", MostEdits);
        }
    }

    public EvolutionRequest Request()
    {
        if (string.IsNullOrWhiteSpace(Reason))
        {
            throw new MalformedRequestException("reason");
        }

        return Edits is { Count: > 0 } ? new(Reason, [.. Edits.Select(EditOf)]) : throw new MalformedRequestException("edits");
    }

    private static ContractEdit EditOf(ContractEditRequest? asked, int index) => asked switch
    {
        null => throw new MalformedRequestException($"edits[{index}]"),
        { Before: null or "" } => throw new MalformedRequestException($"edits[{index}].before"),
        { After: null } => throw new MalformedRequestException($"edits[{index}].after"),
        _ => new(WithUnixLineEnds(asked.Before), WithUnixLineEnds(asked.After)),
    };

    // The contract is searched with these line ends, whatever its file has.
    private static string WithUnixLineEnds(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);
}

/// <summary>A passage of the contract, as written, and what replaces it.</summary>
internal sealed record ContractEditRequest(string? Before, string? After);

/// <summary>The evolution kept: its identifier, its API and <c>inReview</c>; nothing of the team that reviews it (NFR-02).</summary>
internal sealed record ProposedEvolutionView(string Id, string Api, string State);
