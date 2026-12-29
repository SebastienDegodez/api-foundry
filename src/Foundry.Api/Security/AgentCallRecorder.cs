using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// Keeps each call of a connected agent (A6.11), those refused too, apart from the call, once it is answered. What a call asks is read from its address alone: the
/// operation and the names its path holds, never its query, its body nor its answer.
/// </summary>
internal sealed partial class AgentCallRecorder(RecordAgentCallUseCase record, TimeProvider clock, ILogger<AgentCallRecorder> logger) : NotesKeptApart
{
    /// <summary>The operation of a call whose address is none of Foundry.</summary>
    public const string Unknown = "unknown";

    private const string Whose = "an agent";

    /// <summary>The longest name kept: nothing Foundry names is longer, and an agent chooses what it writes in an address.</summary>
    private const int LongestTarget = 200;

    /// <summary>
    /// Notes the call of this agent, which holds <paramref name="held"/>, once it is answered; once only, as a request may be signed in twice. The address is read now: a refusal forgets it.
    /// </summary>
    public void NoteOnceAnswered(HttpContext context, PersonAgent agent, TokenAbility held)
    {
        if (context.Items.ContainsKey(typeof(AgentCallRecorder)))
        {
            return;
        }

        context.Items[typeof(AgentCallRecorder)] = true;
        var (at, action, needed) = (clock.GetUtcNow(), ActionOf(context), PersonalTokenRoutes.NeededByAgent(context));
        context.Response.OnCompleted(() =>
        {
            var entry = new AgentHistoryEntry(new AgentCall(action, AgentResult.Of(held, needed, OutcomeOf(context.Response.StatusCode))), at);
            Keep(Whose, stop => record.HandleAsync(new RecordAgentCallCommand(PassId.New(), agent, entry), stop));
            return Task.CompletedTask;
        });
    }

    protected override void TellUnkept(string whose, string reason) => LogUnkept(logger, reason);

    protected override void Lost(string whose) => LogUnkept(logger, "too many calls wait for the storage");

    private static AgentAction ActionOf(HttpContext context)
    {
        if (context.GetEndpoint() is not RouteEndpoint route)
        {
            return new AgentAction(Unknown, null);
        }

        var named = string.Join(" · ", route.RoutePattern.Parameters.Select(parameter => context.Request.RouteValues[parameter.Name]?.ToString()).Where(value => !string.IsNullOrEmpty(value)));
        return new AgentAction(PersonalTokenRoutes.OperationOf(context.Request.Method, route), named.Length > 0 ? Printable.Of(named.Length > LongestTarget ? named[..LongestTarget] + "…" : named) : null);
    }

    private static AgentOutcome OutcomeOf(int status) => IsRefused(status) ? AgentOutcome.Refused : status >= StatusCodes.Status400BadRequest ? AgentOutcome.Failed : AgentOutcome.Done;

    [LoggerMessage(Level = LogLevel.Warning, Message = "A call of an agent could not be kept, its history does not show it: {Reason}")]
    private static partial void LogUnkept(ILogger logger, string reason);
}
