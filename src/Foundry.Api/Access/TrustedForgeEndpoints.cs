using Foundry.Api.Security;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Access;

/// <summary>
/// The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007, principle 7), for an administrator of the instance signed in to the web
/// page alone. <c>GET /api/admin/trusted-forges</c>: those declared, with the address of the issuer of each, and the journal, the most recent
/// first. <c>POST</c> of the same path, body <c>{ "name": "contoso", "organisation": "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913" }</c>, declares one once its
/// issuer answered; <c>DELETE …/{organisation}</c> withdraws one. Both answer the list as it now is. No route accepts a token of these pipelines yet.
/// </summary>
internal static class TrustedForgeEndpoints
{
    public static RouteGroupBuilder MapTrustedForges(this RouteGroupBuilder api)
    {
        var forges = api.MapAdministration().MapGroup("/trusted-forges");
        forges.MapGet("", async (ListTrustedForgesUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        forges.MapPost("", async (ForgeOrganisationBody? body, HttpContext context, DeclareForgeOrganisationUseCase declare, ListTrustedForgesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await declare.HandleAsync(new DeclareForgeOrganisationCommand(NewId(), new TypedForgeOrganisation(body?.Name, body?.Organisation)), lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
        forges.MapDelete("/{organisation}", async (string organisation, HttpContext context, WithdrawForgeOrganisationUseCase withdraw, ListTrustedForgesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            // What is no identifier is declared by nobody either.
            var declared = ForgeOrganisationId.Read(organisation) ?? throw new ForgeOrganisationNotDeclaredException();
            await withdraw.HandleAsync(new WithdrawForgeOrganisationCommand(NewId(), declared), lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
        return api;
    }

    private static RoleDecisionId NewId() => new(Guid.NewGuid());
}

/// <summary>The body of an organisation declared: the name people know it by, and its identifier at Azure DevOps.</summary>
internal sealed record ForgeOrganisationBody(string? Name, string? Organisation);
