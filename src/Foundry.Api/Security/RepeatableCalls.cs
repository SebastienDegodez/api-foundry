using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;

namespace Foundry.Api.Security;

/// <summary>
/// The creations asked with an <c>Idempotency-Key</c>: the same key and the same content give the first answer again, and create nothing;
/// the same key with another content is refused (422), as is a second call while the first runs (409). Without the header, nothing
/// changes. A call with a key goes to its end even when the caller leaves or Foundry stops: this is the answer they will come back for. A
/// refusal is forgotten, and asking again makes the call. After a failure nobody foresaw, what was made is unknown: the key stays taken.
/// </summary>
internal sealed partial class RepeatableCalls(
    ReadFirstAnswerUseCase read, StartRepeatableCallUseCase start, EndRepeatableCallUseCase end, CallerTeamSpace caller, IHostApplicationLifetime lifetime, ILogger<RepeatableCalls> log)
{
    /// <summary>Between the sign-in and the route: a call the caller may not make is refused before its key is read.</summary>
    public static Task PassAsync(HttpContext context, RequestDelegate next) =>
        context.GetEndpoint()?.Metadata.GetMetadata<RepeatableCreation>() is { } creation && context.Request.Headers.TryGetValue(RepeatableCreation.Header, out var key)
            ? context.RequestServices.GetRequiredService<RepeatableCalls>().AnswerAsync(new Keyed(context, creation, key.ToString()), next)
            : next(context);

    private async Task AnswerAsync(Keyed asked, RequestDelegate next)
    {
        var context = asked.Context;
        var key = IdempotencyKey.Read(asked.Key) ?? throw new MalformedRequestException(RepeatableCreation.Header);
        var id = RepeatableCallId.Of(new KeyHolder(PersonOf(context), caller.WorkingIn(context)), key);
        var print = await CallPrints.OfAsync(context.Request, context.RequestAborted);
        if (await read.HandleAsync(new ReadFirstAnswerQuery(id, print), context.RequestAborted) is { } first)
        {
            await JsonSerializer.Deserialize(first, GivenAnswerJson.Default.GivenAnswer)!.WriteAsync(context.Response);
            return;
        }

        await start.HandleAsync(new StartRepeatableCallCommand(id, print), lifetime.ApplicationStopping);
        using CancellationTokenSource bounded = new(RepeatableCall.LongestRun);
        context.RequestAborted = bounded.Token;
        await MakeAsync(asked, answer => EndAsync(new EndRepeatableCallCommand(id, print, answer), bounded.Token), next);
    }

    /// <summary>Lets the route answer, aside, and tells its end before the caller reads it.</summary>
    private static async Task MakeAsync(Keyed asked, Func<CallAnswer?, Task> ended, RequestDelegate next)
    {
        var response = asked.Context.Response;
        var sent = response.Body;
        using MemoryStream aside = new();
        response.Body = aside;
        try
        {
            await next(asked.Context);
        }
        catch (Exception refused) when (IsARefusal(refused))
        {
            await ended(null);
            throw;
        }
        finally
        {
            response.Body = sent;
        }

        if (response.StatusCode < StatusCodes.Status500InternalServerError)
        {
            await ended(AnswerIn(asked, aside));
        }

        aside.Position = 0;
        await aside.CopyToAsync(sent, asked.Context.RequestAborted);
    }

    /// <summary>Whether Foundry refused the call, which then made nothing: any other failure may come after what was asked was made.</summary>
    private static bool IsARefusal(Exception failure) => failure is BadHttpRequestException || Refusals.Of(failure, Language.English) is not null;

    /// <summary>What to remember of this answer; none when it is not a success.</summary>
    private static CallAnswer? AnswerIn(Keyed asked, MemoryStream body) => asked.Context.Response switch
    {
        { StatusCode: < StatusCodes.Status200OK or >= StatusCodes.Status300MultipleChoices } => null,
        _ when asked.Creation.ShowsASecret => CallAnswer.NeverRepeated,
        var response => CallAnswer.Of(GivenAnswer.TextOf(response, body)),
    };

    /// <summary>What cannot be kept changes nothing to the answer: until it is forgotten, the key answers that the first call has none.</summary>
    private async Task EndAsync(EndRepeatableCallCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await end.HandleAsync(command, cancellationToken);
        }
        catch (Exception unkept)
        {
            LogUnkept(log, unkept.Message);
        }
    }

    /// <summary>The caller as their provider names them; one without identifier, by their name.</summary>
    private static PersonId PersonOf(HttpContext context) => new(
        (context.User.FindFirst("iss") ?? context.User.FindFirst(UserAuthorizationModule.ProviderClaim))?.Value ?? string.Empty,
        context.User.FindFirst("sub")?.Value ?? CallerName.Of(context).Name);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The end of a call with an idempotency key could not be kept: until it is forgotten, the same key answers that the first call has no answer yet: {Reason}")]
    private static partial void LogUnkept(ILogger logger, string reason);

    /// <summary>A call with a key, on a route that takes one.</summary>
    private sealed record Keyed(HttpContext Context, RepeatableCreation Creation, string Key);
}

/// <summary>An answer as it was given, to give it again.</summary>
internal sealed record GivenAnswer(int Status, string? Type, string? Location, string Body)
{
    public static string TextOf(HttpResponse response, MemoryStream body) => JsonSerializer.Serialize(
        new GivenAnswer(response.StatusCode, response.ContentType, response.Headers.Location, Encoding.UTF8.GetString(body.GetBuffer(), 0, (int)body.Length)), GivenAnswerJson.Default.GivenAnswer);

    public Task WriteAsync(HttpResponse response)
    {
        response.StatusCode = Status;
        response.ContentType = Type;
        response.Headers.Location = Location;
        return response.WriteAsync(Body, response.HttpContext.RequestAborted);
    }
}

[JsonSerializable(typeof(GivenAnswer))]
internal sealed partial class GivenAnswerJson : JsonSerializerContext;
