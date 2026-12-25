using Foundry.Api.Security;
using Foundry.Application.TeamSpace;
using Foundry.Domain.TeamContext;

namespace Foundry.Api.Access;

/// <summary>
/// The assignments of the APIs to the team spaces (A4.1, principle 7), for an administrator of the instance alone, as the use cases
/// decide (<c>NotAnAdministrator</c>, 403, whatever is asked). <c>GET /api/admin/api-assignments</c>: the APIs, those without owner
/// first, and the journal, the most recent first. <c>PUT</c> of the same path, body
/// <c>{ "api": "api-paiement", "space": "paiements", "confirmed": ["lumen-bank"] }</c>, assigns one or transfers it. <c>DELETE</c>, with
/// <c>api</c> and <c>confirmed</c>, repeated, in the query, withdraws its assignment. An API open to partner companies is refused (409)
/// with their names until <c>confirmed</c> gives the slug of each. Both answer the assignments as they now are.
/// </summary>
internal static class ApiAssignmentEndpoints
{
    public static RouteGroupBuilder MapApiAssignments(this RouteGroupBuilder api)
    {
        var assignments = api.MapGroup("/admin/api-assignments");
        assignments.MapGet("", async (ListApiAssignmentsUseCase list, CancellationToken cancellationToken) =>
            await list.HandleAsync(new ListApiAssignmentsQuery(), cancellationToken));
        assignments.MapPut("", async (ApiAssignmentBody? body, HttpContext context, AssignApiUseCase assign, ListApiAssignmentsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await assign.HandleAsync(new AssignApiCommand(NewId(), body?.Api, body?.Space, ReadIn(body?.Confirmed), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListApiAssignmentsQuery(), context.RequestAborted);
        });
        assignments.MapDelete("", async (string? api, string[]? confirmed, HttpContext context, WithdrawApiAssignmentUseCase withdraw, ListApiAssignmentsUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await withdraw.HandleAsync(new WithdrawApiAssignmentCommand(NewId(), api, ReadIn(confirmed), CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListApiAssignmentsQuery(), context.RequestAborted);
        });
        return api;
    }

    private static ApiAssignmentDecisionId NewId() => new(Guid.NewGuid());

    private static PartnersRead ReadIn(IReadOnlyList<string?>? confirmed) => new([.. (confirmed ?? []).OfType<string>()]);
}

/// <summary>The body of an API assigned: its name, the team space, and the slugs of the partner companies the person read it is open to.</summary>
internal sealed record ApiAssignmentBody(string? Api, string? Space, IReadOnlyList<string?>? Confirmed);
