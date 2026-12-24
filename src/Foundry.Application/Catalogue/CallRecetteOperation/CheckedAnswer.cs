using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The answer of a recette as it may be shown (NFR-04), and what is told of it. In a body in JSON, a mark stands for each value
/// and each name that repeats a part of the secret, and the rest is the recette's. Any other body is shown whole or not at all:
/// not when it repeats a part of the secret, nor when it holds a backslash, the start of an escape no one here can read. The media
/// type is looked at apart. What cannot be read is never taken for what does not repeat the secret.
/// </summary>
internal sealed record CheckedAnswer(MockAnswer Answer, IReadOnlyList<CallNotice> Notices)
{
    private const char Escape = '\\';

    /// <summary>Whether the body is there, but for its marks.</summary>
    public bool HasBody => !Notices.Any(notice => notice is CallNotice.AnswerWithheld or CallNotice.AnswerUnchecked);

    public static CheckedAnswer Of(RecetteSecret secret, MockAnswer answer, ICallBodies bodies)
    {
        var (body, said) = Body(secret, answer.Body, bodies.Without(secret, answer.Body));
        var typed = secret.IsRepeatedIn(answer.MediaType);
        return new(
            answer with { Body = body, MediaType = typed ? RecetteSecret.Mark : answer.MediaType },
            [.. typed ? [CallNotice.MediaTypeWithheld] : Array.Empty<CallNotice>(), .. said]);
    }

    private static (string Body, CallNotice[] Said) Body(RecetteSecret secret, string body, string? marked) => marked switch
    {
        null when secret.IsRepeatedIn(body) => (string.Empty, [CallNotice.AnswerWithheld]),
        null when body.Contains(Escape, StringComparison.Ordinal) => (string.Empty, [CallNotice.AnswerUnchecked]),
        null => (body, []),
        _ => (marked, marked == body ? [] : [CallNotice.ValuesWithheld]),
    };
}
