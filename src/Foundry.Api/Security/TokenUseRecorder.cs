using System.Threading.Channels;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>Keeps the last use of the personal tokens (A6.4) and of the agents (A6.10) apart from their calls, once they are answered.</summary>
internal sealed partial class TokenUseRecorder(RecordTokenUseUseCase record, RecordAgentUseUseCase recordAgent, TimeProvider clock, ILogger<TokenUseRecorder> logger)
    : NotesKeptApart(BoundedChannelFullMode.DropOldest)
{
    /// <summary>Notes the use of this token once the call is answered, unless the answer refuses it: a token that opens nothing has not served.</summary>
    public void NoteOnceAnswered(HttpContext context, TokenFingerprint token) =>
        NoteOnceServed(context, "a personal token", at => stop => record.HandleAsync(new RecordTokenUseCommand(PassId.New(), new TokenUse(token, at)), stop));

    /// <summary>Notes the activity of this agent in the same way: a call it is refused is none.</summary>
    public void NoteOnceAnswered(HttpContext context, PersonAgent agent) =>
        NoteOnceServed(context, "an agent", at => stop => recordAgent.HandleAsync(new RecordAgentUseCommand(PassId.New(), new AgentUse(agent, at)), stop));

    protected override void TellUnkept(string whose, string reason) => LogUnkept(logger, whose, reason);

    private void NoteOnceServed(HttpContext context, string whose, Func<DateTimeOffset, Func<CancellationToken, Task>> keptAt) => context.Response.OnCompleted(() =>
    {
        if (!IsRefused(context.Response.StatusCode))
        {
            Keep(whose, keptAt(clock.GetUtcNow()));
        }

        return Task.CompletedTask;
    });

    [LoggerMessage(Level = LogLevel.Warning, Message = "The last use of {Whose} could not be kept, its page shows the former one: {Reason}")]
    private static partial void LogUnkept(ILogger logger, string whose, string reason);
}
