using Foundry.Api.Security;
using System.Globalization;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The « Calendrier » panel of the « Changements » page of an API (FR-305, NFR-03), signed in, no team space asked: the use
/// cases read the teams of the user. <c>GET /api/portal/apis/{name}/calendar</c>: the new version and since when it
/// is available on the mock, the date until which the old version stays served, the date of the last verification and
/// whether it is stale, and the team of the caller that may change the date. <c>POST …/calendar/service-end</c>, body
/// <c>{ "version": "2.4.1", "servedUntil": "2027-06-30" }</c>, fixes or moves that date for the owner team and answers the
/// panel as it now is; refused with <c>MalformedRequest</c> (400), <c>ApiManagementMissing</c> (403, a member of the owner team without « API: Manage »),
/// <c>ServiceEndReservedToOwnerTeam</c> (403),
/// <c>ServiceEndVersionUnknown</c> (404), <c>ServiceEndPassed</c> (409) and <c>ServiceEndInThePast</c> (422).
/// <c>GET …/calendar/migrations</c>: the teams migrated to the new version over the teams seen calling either version, and
/// for the owner team alone the teams remaining with their calls by version (EP-003-S11, FR-303, NFR-02).
/// </summary>
internal static class CalendarEndpoints
{
    public static RouteGroupBuilder MapCalendar(this RouteGroupBuilder api)
    {
        var calendar = api.MapGroup("/portal/apis/{name}/calendar");
        calendar.MapGet("", async (string name, ReadApiCalendarUseCase read, CancellationToken cancellationToken) =>
            await read.HandleAsync(new ReadApiCalendarQuery(new ApiName(name)), cancellationToken)).OfAnApiSeen();
        calendar.MapGet("/migrations", async (string name, Paging paging, ReadTeamMigrationsUseCase read, CancellationToken cancellationToken) =>
            paging.Of(await read.HandleAsync(new ReadTeamMigrationsQuery(new ApiName(name)), cancellationToken), answer => answer.Remaining ?? [],
                (answer, rows) => answer.Remaining is null ? answer : answer with { Remaining = rows })).OfAnApiSeen();
        calendar.MapPost("/service-end", async (string name, ServiceEndAnnouncementBody? body, HttpContext context,
            AnnounceServiceEndUseCase announce, ReadApiCalendarUseCase read, IHostApplicationLifetime lifetime) =>
        {
            await announce.HandleAsync(new AnnounceServiceEndCommand(new AnnouncementId(Guid.NewGuid()), new ApiName(name), EndOf(body)), lifetime.ApplicationStopping);
            return await read.HandleAsync(new ReadApiCalendarQuery(new ApiName(name)), context.RequestAborted);
        });
        return api;
    }

    /// <summary>The date announced: refused when the version is missing or blank, or the date is missing or no day written <c>yyyy-MM-dd</c>.</summary>
    private static ServiceEnd EndOf(ServiceEndAnnouncementBody? body)
    {
        var version = body?.Version?.Trim() is { Length: > 0 } written ? written : throw new MalformedRequestException("version");
        return DateOnly.TryParseExact(body?.ServedUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var until)
            ? new ServiceEnd(new ApiVersion(version), until)
            : throw new MalformedRequestException("servedUntil");
    }
}

/// <summary>The body of an announcement of the date until which a version stays served: the version and the day, <c>yyyy-MM-dd</c>.</summary>
internal sealed record ServiceEndAnnouncementBody(string? Version, string? ServedUntil);
