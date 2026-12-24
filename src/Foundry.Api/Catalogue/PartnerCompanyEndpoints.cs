using Foundry.Api.Security;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The partner companies the platform welcomes by their federated identity (FR-603, NFR-07). In the Administration, for an
/// administrator only (<c>NotAnAdministrator</c>, 403, the use cases checking it too): every partner company
/// and the journal of what was decided about them (<c>GET /api/admin/partner-companies</c>), the declaration of one, its name,
/// its issuer and its administrator (<c>POST /api/admin/partner-companies</c>), its change, the address of its portal among the
/// rest (<c>PUT /api/admin/partner-companies/{company}</c>), and its withdrawal
/// (<c>DELETE /api/admin/partner-companies/{company}?revision=</c>), each answered as the list is; refused with
/// <c>PartnerIssuerReserved</c>, <c>PartnerIssuerUnreadable</c>, <c>PartnerAdministratorUnreadable</c>,
/// <c>PartnerPortalAddressUnreadable</c> or <c>PartnerCompanyNameUnreadable</c> (422), <c>PartnerIssuerTaken</c>,
/// <c>PartnerPortalAddressTaken</c> or <c>PartnerCompanyAlreadyDeclared</c> (409), and, for a company that is there already,
/// <c>PartnerCompanyUnknown</c> (404), <c>PartnerCompanySeeded</c> or <c>PartnerCompanyChanged</c> (409), another decision having
/// been made since the one its <c>revision</c> names. At the
/// address of a portal, for anyone: <c>GET /api/partner/portals/{company}</c>, signed out, names the company and the address of
/// its sign-in; signed in, the portal of one's own company. A former address of a portal answers as the present one, which it
/// names. Any other address answers <c>PageNotFound</c> (404), the same whether the company exists, was withdrawn or never was, and whether its browser sign-in is on or not; a client that asks too often is told to wait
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
            await declare.HandleAsync(new DeclarePartnerCompanyCommand(NewId(), PartnerCompanyBody.CompanyOf(declared), CallerOf(context)), lifetime.ApplicationStopping);
            return await DecidedAsync(context, list, partners, lifetime);
        });
        // What the people of the company lose, they lose here at once and on the other replicas within a minute (PartnerProviders).
        administration.MapPut("/partner-companies/{company}", async (string company, HttpContext context, PartnerCompanyFormBody? form, ChangePartnerCompanyUseCase change,
            ListPartnerCompaniesUseCase list, PartnerProviders partners, IHostApplicationLifetime lifetime) =>
        {
            var command = new ChangePartnerCompanyCommand(NewId(), new PartnerCompanyRead(company, form?.Revision), PartnerCompanyFormBody.FormOf(form), CallerOf(context));
            await change.HandleAsync(command, lifetime.ApplicationStopping);
            return await DecidedAsync(context, list, partners, lifetime);
        });
        administration.MapDelete("/partner-companies/{company}", async (string company, string? revision, HttpContext context, WithdrawPartnerCompanyUseCase withdraw,
            ListPartnerCompaniesUseCase list, PartnerProviders partners, IHostApplicationLifetime lifetime) =>
        {
            await withdraw.HandleAsync(new WithdrawPartnerCompanyCommand(NewId(), new PartnerCompanyRead(company, revision), CallerOf(context)), lifetime.ApplicationStopping);
            return await DecidedAsync(context, list, partners, lifetime);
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

    private static PartnerDeclarationId NewId() => new(Guid.NewGuid());

    private static PartnerDecider CallerOf(HttpContext context) => new(CallerName.Of(context).Name);

    /// <summary>The answer to a decision: this replica knows the companies as they now are, and tells them.</summary>
    private static async Task<PartnerCompaniesViewModel> DecidedAsync(
        HttpContext context, ListPartnerCompaniesUseCase list, PartnerProviders partners, IHostApplicationLifetime lifetime)
    {
        await partners.RefreshAsync(lifetime.ApplicationStopping);
        return await list.HandleAsync(new ListPartnerCompaniesQuery(), context.RequestAborted);
    }
}

/// <summary>The partner company an administrator declares: its name, the address of its issuer, the e-mail address of its administrator.</summary>
internal sealed record PartnerCompanyBody(string? Name, string? Issuer, string? Administrator)
{
    public static FederatedCompany CompanyOf(PartnerCompanyBody? declared) => new(
        PartnerCompany.Named(declared?.Name), new PartnerFederation(PartnerIssuer.Of(declared?.Issuer), PartnerAdministrator.Of(declared?.Administrator)));
}

/// <summary>
/// The form of a partner company an administrator changes: its name, the address of its portal, its issuer, its administrator, and
/// the last decision about it when they read it (<c>revision</c>).
/// </summary>
internal sealed record PartnerCompanyFormBody(string? Name, string? Address, string? Issuer, string? Administrator, string? Revision)
{
    public static PartnerCompanyForm FormOf(PartnerCompanyFormBody? form) => new(
        form?.Name, PortalAddress.Of(form?.Address), new PartnerFederation(PartnerIssuer.Of(form?.Issuer), PartnerAdministrator.Of(form?.Administrator)));
}

/// <summary>The portal at an address: its company, the address it answers at now, and the one that signs its people in; none once signed in.</summary>
internal sealed record PartnerPortalView(string Company, string Name, string Address, string? SignIn)
{
    public static PartnerPortalView Entered(PartnerPortalViewModel portal) => new(portal.Company, portal.Name, portal.Address, null);

    public static PartnerPortalView ToSignIn(PartnerPortalViewModel portal) => new(portal.Company, portal.Name, portal.Address, PartnerSession.SignInAt(portal.Company));
}
