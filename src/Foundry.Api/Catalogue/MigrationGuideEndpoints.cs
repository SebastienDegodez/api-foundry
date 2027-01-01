using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The migration guides of the breaking changes of an API (FR-304, FR-410, NFR-02), signed in, no team space asked: the use
/// cases read the teams of the user. <c>GET /api/portal/apis/{name}/migration-guides/review</c>: the review of the
/// owner team, each guide proposed with its calls before and after in C#, accepted or rejected; nothing for a caller of no
/// owner team. <c>POST …/migration-guides/{guide}/accept</c>, body <c>{ "explanation": "…" }</c> (the explanation as
/// corrected, 1 to 4000 characters), publishes it; <c>POST …/migration-guides/{guide}/reject</c> publishes nothing; both
/// answer the review as it now is, refused with <c>MigrationGuideNotFound</c> (404) and
/// <c>MigrationGuideAlreadyReviewed</c> (409). <c>GET /api/portal/apis/{name}/migration-guides</c>: the guides published,
/// for every signed-in person.
/// </summary>
internal static class MigrationGuideEndpoints
{
    /// <summary>The longest explanation a guide keeps.</summary>
    private const int LongestExplanation = 4000;

    public static RouteGroupBuilder MapMigrationGuides(this RouteGroupBuilder api)
    {
        var guides = api.MapGroup("/portal/apis/{name}/migration-guides");
        guides.MapGet("", async (string name, Paging paging, ReadMigrationGuidesUseCase read, CancellationToken cancellationToken) =>
            PublishedMigrationGuidesPageView.Of(await read.HandleAsync(new ReadMigrationGuidesQuery(new ApiName(name)), cancellationToken), paging)).OfAnApiSeen();
        guides.MapGet("/review", async (string name, Paging paging, ReviewMigrationGuidesUseCase review, CancellationToken cancellationToken) =>
            MigrationGuidesReviewPageView.Of(await review.HandleAsync(new ReviewMigrationGuidesQuery(new ApiName(name)), cancellationToken), paging)).OfAnApiSeen();
        guides.MapPost("/{guide}/accept", async (string name, string guide, MigrationGuideAcceptance? acceptance, HttpContext context,
            AcceptMigrationGuideUseCase accept, ReviewMigrationGuidesUseCase review, IHostApplicationLifetime lifetime) =>
        {
            await accept.HandleAsync(new AcceptMigrationGuideCommand(new ApiName(name), new MigrationGuideId(guide), ExplanationOf(acceptance)), lifetime.ApplicationStopping);
            return await review.HandleAsync(new ReviewMigrationGuidesQuery(new ApiName(name)), context.RequestAborted);
        }).WithMetadata(new LongText("explanation", LongestExplanation));
        guides.MapPost("/{guide}/reject", async (string name, string guide, HttpContext context,
            RejectMigrationGuideUseCase reject, ReviewMigrationGuidesUseCase review, IHostApplicationLifetime lifetime) =>
        {
            await reject.HandleAsync(new RejectMigrationGuideCommand(new ApiName(name), new MigrationGuideId(guide)), lifetime.ApplicationStopping);
            return await review.HandleAsync(new ReviewMigrationGuidesQuery(new ApiName(name)), context.RequestAborted);
        });
        return api;
    }

    /// <summary>The explanation accepted, trimmed: refused when missing, or blank.</summary>
    private static GuideExplanation ExplanationOf(MigrationGuideAcceptance? acceptance) =>
        acceptance?.Explanation?.Trim() is { Length: > 0 } text
            ? new GuideExplanation(text)
            : throw new MalformedRequestException("explanation");
}

/// <summary>The body of the acceptance of a guide: its explanation as the owner team corrected it.</summary>
internal sealed record MigrationGuideAcceptance(string? Explanation);
