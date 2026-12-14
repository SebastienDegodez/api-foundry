using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Http.Headers;

namespace Foundry.Api.Shared;

/// <summary>
/// The language a person reads Foundry in (E1.21): the first supported one of the languages their request accepts, the
/// most preferred first (<c>Accept-Language</c> by quality, ties in the order written), English otherwise.
/// </summary>
internal static class RequestLanguage
{
    public static Language Of(HttpRequest request) =>
        Language.PreferredAmong([.. request.GetTypedHeaders().AcceptLanguage
            .OrderByDescending(language => language.Quality ?? 1)
            // Stryker disable once String : a language parsed from the header always has its text; the default is never read
            .Select(language => language.Value.Value ?? string.Empty)]);
}
