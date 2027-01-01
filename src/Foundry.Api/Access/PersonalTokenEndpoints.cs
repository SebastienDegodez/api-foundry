using System.Security.Cryptography;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Foundry.Api.Access;

/// <summary>
/// « Mes jetons » (A6.1): the personal tokens of the person signed in to the web page, who alone reads and creates them.
/// <c>GET /api/my-tokens</c>: those they created, and when their groups were last read. <c>POST</c> of the same path, body
/// <c>{ "name": "poste de Karim", "space": "checkout", "permission": "reading", "days": 30 }</c>, draws one and answers it (201), this
/// once, with the list as it now is. <c>GET /api/admin/team-spaces/{space}/personal-tokens</c> and <c>GET /api/admin/personal-tokens</c>
/// (A6.4): those of a team space for its administrators, all of them for those of the instance, signed in to the web page, and whose each is.
/// <c>DELETE /api/personal-tokens/{id}</c> revokes one (204), for whoever reads it in one of these lists; anyone else is answered as for an
/// identifier no token has (<c>PersonalTokenNotFound</c>, 404). <c>GET /api/admin/personal-token-policy</c> (A6.2): what the instance allows its tokens, and who decided it,
/// for its administrators. <c>PATCH</c> of the same path, body <c>{ "open": true, "longestDays": 30, "strongestPermission": "generation" }</c>, changes what the body names
/// alone and answers the same; both give the version of the policy (<see cref="SettingTag"/>). No cache keeps any answer.
/// </summary>
internal static class PersonalTokenEndpoints
{
    public static RouteGroupBuilder MapPersonalTokens(this RouteGroupBuilder api)
    {
        var mine = Unkept(api.MapGroup("/my-tokens"));
        mine.MapGet("", async (Paging paging, ListPersonalTokensUseCase list, CancellationToken cancellationToken) =>
            PersonalTokensPageView.Of(await list.HandleAsync(cancellationToken), paging));
        mine.MapPost("", async (PersonalTokenBody? body, HttpContext context, CreatePersonalTokenUseCase create, ListPersonalTokensUseCase list, IHostApplicationLifetime lifetime) =>
        {
            var token = PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes));
            await create.HandleAsync(
                new CreatePersonalTokenCommand(new PersonalTokenId(Guid.NewGuid()), token.Fingerprint(), new TypedToken(body?.Name, body?.Space, body?.Permission, body?.Days)),
                lifetime.ApplicationStopping);
            var created = await list.HandleAsync(context.RequestAborted);
            return TypedResults.Created((string?)null, new CreatedPersonalTokenView(token.Reveal(), created.Tokens, created.GroupsReadAt, created.Policy));
        }).TakesAnIdempotencyKey(showsASecret: true);
        mine.MapDelete("/{id}", RevokeAsync);
        Unkept(api.MapGroup("/admin/team-spaces/{space}/personal-tokens").OfASpaceKnown()).MapGet("", async (string space, Paging paging, ListSpaceTokensUseCase list, CancellationToken cancellationToken) =>
            IssuedTokensPageView.Of(await list.HandleAsync(new ListSpaceTokensQuery(AccessRequests.SpaceOf(space)), cancellationToken), paging));
        Unkept(api.MapAdministration()).MapGet("/personal-tokens", async (Paging paging, ListInstanceTokensUseCase list, CancellationToken cancellationToken) =>
            IssuedTokensPageView.Of(await list.HandleAsync(cancellationToken), paging));
        var policy = Unkept(api.MapAdministration()).MapGroup("/personal-token-policy");
        policy.MapGet("", async (Paging paging, HttpContext context, ReadTokenPolicyUseCase read) =>
            paging.Of(await ReadAsync(context, read), answer => answer.Decisions, (answer, rows) => answer with { Decisions = rows }));
        policy.MapPatch("", async (TokenPolicyBody? body, HttpContext context, DecideTokenPolicyUseCase decide, ReadTokenPolicyUseCase read, IHostApplicationLifetime lifetime) =>
        {
            await decide.HandleAsync(
                new DecideTokenPolicyCommand(new RoleDecisionId(Guid.NewGuid()), new TypedTokenPolicy(body?.Open, body?.LongestDays, body?.StrongestPermission), SettingTag.ReadBy(context.Request)),
                lifetime.ApplicationStopping);
            return await ReadAsync(context, read);
        });
        Unkept(api.MapGroup("/personal-tokens")).MapDelete("/{id}", RevokeAsync);
        return api;
    }

    private static async Task<NoContent> RevokeAsync(string id, RevokePersonalTokenUseCase revoke, IHostApplicationLifetime lifetime)
    {
        await revoke.HandleAsync(new RevokePersonalTokenCommand(TokenOf(id)), lifetime.ApplicationStopping);
        return TypedResults.NoContent();
    }

    private static async Task<TokenPolicyJournalViewModel> ReadAsync(HttpContext context, ReadTokenPolicyUseCase read)
    {
        var held = await read.HandleAsync(context.RequestAborted);
        SettingTag.Give(context, held.Version);
        return held;
    }

    private static RouteGroupBuilder Unkept(RouteGroupBuilder routes) => routes.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });

    /// <summary>What names no token at all is answered as a token nobody created.</summary>
    private static PersonalTokenId TokenOf(string id) => Guid.TryParse(id, out var token) ? new PersonalTokenId(token) : throw new PersonalTokenNotFoundException();
}

/// <summary>The body of a personal token to create: its name, its team space, its permission (<c>reading</c>, <c>generation</c>, <c>proposal</c>) and its days.</summary>
internal sealed record PersonalTokenBody(string? Name, string? Space, string? Permission, int? Days);

/// <summary>What an administrator changes of the policy of the personal tokens: whether they are open, the days of the longest one, the strongest permission; none leaves what holds.</summary>
internal sealed record TokenPolicyBody(bool? Open, int? LongestDays, string? StrongestPermission);

/// <summary>The one answer that shows a personal token, with the tokens of the person as they now are and what the instance allows them.</summary>
internal sealed record CreatedPersonalTokenView(string Token, IReadOnlyList<PersonalTokenViewModel> Tokens, DateTimeOffset? GroupsReadAt, TokenPolicyViewModel Policy)
{
    /// <summary>Written in a text by mistake, it does not give the token.</summary>
    public override string ToString() => nameof(CreatedPersonalTokenView);
}
