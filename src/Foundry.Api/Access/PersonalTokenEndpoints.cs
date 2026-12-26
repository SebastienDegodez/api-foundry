using System.Security.Cryptography;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Access;

/// <summary>
/// « Mes jetons » (A6.1): the personal tokens of the person signed in to the web page, who alone reads and creates them.
/// <c>GET /api/my-tokens</c>: those they created, and when their groups were last read. <c>POST</c> of the same path, body
/// <c>{ "name": "poste de Karim", "space": "checkout", "permission": "reading", "days": 30 }</c>, draws one and answers it (201), this
/// once, with the list as it now is. No cache keeps either answer.
/// </summary>
internal static class PersonalTokenEndpoints
{
    public static RouteGroupBuilder MapPersonalTokens(this RouteGroupBuilder api)
    {
        var mine = api.MapGroup("/my-tokens").AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        mine.MapGet("", async (ListPersonalTokensUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        mine.MapPost("", async (PersonalTokenBody? body, HttpContext context, CreatePersonalTokenUseCase create, ListPersonalTokensUseCase list, IHostApplicationLifetime lifetime) =>
        {
            var token = PersonalTokenText.Of(RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes));
            await create.HandleAsync(
                new CreatePersonalTokenCommand(new PersonalTokenId(Guid.NewGuid()), token.Fingerprint(), new TypedToken(body?.Name, body?.Space, body?.Permission, body?.Days)),
                lifetime.ApplicationStopping);
            var created = await list.HandleAsync(context.RequestAborted);
            return TypedResults.Created((string?)null, new CreatedPersonalTokenView(token.Reveal(), created.Tokens, created.GroupsReadAt));
        });
        return api;
    }
}

/// <summary>The body of a personal token to create: its name, its team space, its permission (<c>reading</c>, <c>generation</c>, <c>proposal</c>) and its days.</summary>
internal sealed record PersonalTokenBody(string? Name, string? Space, string? Permission, int? Days);

/// <summary>The one answer that shows a personal token, with the tokens of the person as they now are.</summary>
internal sealed record CreatedPersonalTokenView(string Token, IReadOnlyList<PersonalTokenViewModel> Tokens, DateTimeOffset? GroupsReadAt)
{
    /// <summary>Written in a text by mistake, it does not give the token.</summary>
    public override string ToString() => nameof(CreatedPersonalTokenView);
}
