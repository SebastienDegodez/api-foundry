using Foundry.Api.Security;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The partner companies the platform welcomes by their federated identity (FR-603, NFR-07). In the Administration, for an
/// administrator only (<c>NotAnAdministrator</c>, 403, the use cases checking it too): every partner company
/// (<c>GET /api/admin/partner-companies</c>) and the declaration of one, its name, its issuer and its administrator
/// (<c>POST /api/admin/partner-companies</c>, answered with every partner company), refused with
/// <c>PartnerIssuerReserved</c>, <c>PartnerIssuerUnreadable</c>, <c>PartnerAdministratorUnreadable</c> or
/// <c>PartnerCompanyNameUnreadable</c> (422), <c>PartnerIssuerTaken</c> or <c>PartnerCompanyAlreadyDeclared</c> (409). At the
/// address of a portal, for anyone: <c>GET /api/partner/portals/{company}</c>, signed out, names the company and the address of
/// its sign-in; signed in, the portal of one's own company. Any other address answers <c>PageNotFound</c> (404), the same
/// whether the company exists or not, and whether its browser sign-in is on or not; a client that asks too often is told to wait
/// (<c>TooManyRequests</c>, 429, <see cref="PortalAddressLimit"/>).
/// </summary>
internal static class PartnerCompanyEndpoints
{
    public static RouteGroupBuilder MapPartnerCompanies(this RouteGroupBuilder api)
    {
        var administration = api.MapAdministration();
        administration.MapGet("/partner-companies", async (ListPartnerCompaniesUseCase list, CancellationToken cancellationToken) =>
            await list.HandleAsync(new ListPartnerCompaniesQuery(), cancellationToken));
        // The answer is a read after the write; the people of the company sign in from now on, without a restart (Q5).
        administration.MapPost("/partner-companies", async (HttpContext context, PartnerCompanyBody? declared, DeclarePartnerCompanyUseCase declare,
            ListPartnerCompaniesUseCase list, PartnerProviders partners, IHostApplicationLifetime lifetime) =>
        {
            var command = new DeclarePartnerCompanyCommand(
                new PartnerDeclarationId(Guid.NewGuid()), PartnerCompanyBody.CompanyOf(declared), new PartnerDecider(CallerName.Of(context).Name));
            await declare.HandleAsync(command, lifetime.ApplicationStopping);
            await partners.RefreshAsync(lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListPartnerCompaniesQuery(), context.RequestAborted);
        });
        return api;
    }

    public static RouteGroupBuilder MapPartnerPortalAddresses(this RouteGroupBuilder partner)
    {
        partner.MapGet("/portals/{company}", async (string company, HttpContext context, ReadPartnerPortalUseCase read, ReadPartnerSignInUseCase signIn,
            CancellationToken cancellationToken) =>
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                return PartnerPortalView.Entered(await read.HandleAsync(new ReadPartnerPortalQuery(company), cancellationToken));
            }

            // Without a sign-in of the browser on the server, no one signs in at a partner's provider: no such page.
            return context.RequestServices.GetService<BrowserSessionSettings>() is not null
                ? PartnerPortalView.ToSignIn(await signIn.HandleAsync(new ReadPartnerSignInQuery(company), cancellationToken))
                : throw new PartnerPageNotFoundException();
        }).AllowAnonymous();
        return partner;
    }
}

/// <summary>The partner company an administrator declares: its name, the address of its issuer, the e-mail address of its administrator.</summary>
internal sealed record PartnerCompanyBody(string? Name, string? Issuer, string? Administrator)
{
    public static FederatedCompany CompanyOf(PartnerCompanyBody? declared) => new(
        PartnerCompany.Named(declared?.Name), new PartnerFederation(PartnerIssuer.Of(declared?.Issuer), PartnerAdministrator.Of(declared?.Administrator)));
}

/// <summary>The portal at an address: its company, and the address that signs its people in; none once signed in.</summary>
internal sealed record PartnerPortalView(string Company, string Name, string? SignIn)
{
    public static PartnerPortalView Entered(PartnerPortalViewModel portal) => new(portal.Company, portal.Name, null);

    public static PartnerPortalView ToSignIn(PartnerPortalViewModel portal) => new(portal.Company, portal.Name, PartnerSession.SignInAt(portal.Company));
}
