using Foundry.Api.Shared;
using Foundry.Api.Security;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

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
/// been made since the one its <c>revision</c> names. <c>GET /api/admin/partner-companies/{company}/export</c> gives one as a file
/// (<c>schemas/partner-company.v1.json</c>), to download; <c>POST /api/admin/partner-companies/import</c>, that file as its body, declares
/// it again and proposes its openings to the owner teams, answered with what became of each API, none once the company is declared but that cannot be read; refused with
/// <c>PartnerFileUnreadable</c> or <c>PartnerFileVersionUnknown</c> (422), <c>PartnerFileTooLarge</c> (413), as a declaration, or with
/// <c>CatalogueNotReadYet</c> (503). The file holds the e-mail of a person: neither is stored by a cache on the way. At the
/// address of a portal, for anyone: <c>GET /api/partner/portals/{company}</c>, signed out, names the company and the address of
/// its sign-in; signed in, the portal of one's own company. A former address of a portal answers as the present one, which it
/// names. Any other address answers <c>PageNotFound</c> (404), the same whether the company exists, was withdrawn or never was, and whether its browser sign-in is on or not; a client that asks too often is told to wait
/// (<c>TooManyRequests</c>, 429, <see cref="PortalAddressLimit"/>).
/// </summary>
internal static partial class PartnerCompanyEndpoints
{
    private const string NotStored = "no-store";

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
        administration.MapGet("/partner-companies/{company}/export", async (string company, HttpContext context, ExportPartnerCompanyUseCase export, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = NotStored;
            var exported = await export.HandleAsync(new ExportPartnerCompanyQuery(company), cancellationToken);
            context.Response.Headers.ContentDisposition = $"attachment; filename=\"partner-{exported.Company}.json\"";
            return Results.Text(exported.Document, "application/json");
        });
        administration.MapPost("/partner-companies/import", ImportAsync);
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

    /// <summary>
    /// Imports the file of the body: what it says is read here alone, and forgotten with the request. Once the company is declared the
    /// answer says so, whatever cannot be read after it: told as refused, it would be imported again.
    /// </summary>
    private static async Task<PartnerCompanyImportedView> ImportAsync(HttpContext context, ImportPartnerCompanyUseCase import, ReadPartnerCompanyImportUseCase read,
        PartnerProviders partners, IHostApplicationLifetime lifetime, ILoggerFactory logs)
    {
        context.Response.Headers.CacheControl = NotStored;
        var (id, file) = (NewId(), await FileOf(context));
        await import.HandleAsync(new ImportPartnerCompanyCommand(id, file, CallerOf(context)), lifetime.ApplicationStopping);
        try
        {
            await partners.RefreshAsync(lifetime.ApplicationStopping);
            return new(PartnerCompanyImportView.Of(await read.HandleAsync(new ReadPartnerCompanyImportQuery(id, file), context.RequestAborted)));
        }
        catch (Exception unread) when (!context.RequestAborted.IsCancellationRequested)
        {
            LogUnread(logs.CreateLogger(typeof(PartnerCompanyEndpoints)), unread);
            return new(null);
        }
    }

    /// <summary>The file of the body, and no more than a byte beyond the largest one read, which tells it is too large. It comes under any type of content: its texts are measured here.</summary>
    private static async Task<ReadOnlyMemory<byte>> FileOf(HttpContext context)
    {
        var file = new byte[(IPartnerCompanyFilesGateway.LargestKibibytes * 1024) + 1];
        var read = file.AsMemory(0, await context.Request.Body.ReadAtLeastAsync(file, file.Length, throwOnEndOfStream: false, context.RequestAborted));
        new ReceivedJson(ReceivedSizes.Of(context)).Hold(read.Span);
        return read;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A partner company was imported, but what became of its openings could not be read")]
    private static partial void LogUnread(ILogger logger, Exception failure);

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

/// <summary>What an import that was made became; none when it could not be read after it.</summary>
internal sealed record PartnerCompanyImportedView(PartnerCompanyImportView? Imported);

/// <summary>
/// The company imported, the names of the APIs that await their owner team, those it decided already, those no team owns, those not
/// found in the catalogue, and how many the file counted without naming them.
/// </summary>
internal sealed record PartnerCompanyImportView(
    string Name, IReadOnlyList<string> Awaiting, IReadOnlyList<string> Decided, IReadOnlyList<string> WithoutOwner, IReadOnlyList<string> NotFound, int Unnamed)
{
    public static PartnerCompanyImportView Of(PartnerCompanyImportViewModel imported) => new(
        imported.Name, Names(imported.Awaiting), Names(imported.Decided), Names(imported.WithoutOwner), Names(imported.NotFound), imported.Unnamed);

    private static IReadOnlyList<string> Names(IReadOnlyList<ApiName> apis) => [.. apis.Select(api => api.Value)];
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
