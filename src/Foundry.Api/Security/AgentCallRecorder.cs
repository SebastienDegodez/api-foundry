using System.Collections.Concurrent;
using System.Threading.Channels;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// Keeps each call of a connected agent (A6.11), those refused too, apart from the call, once it is answered. What a call asks is read from its address alone: the
/// operation and the names its path holds, never its query, its body nor its answer. An agent that calls faster than the storage writes loses its own newest calls, never
/// those already noted nor those of another agent.
/// </summary>
internal sealed partial class AgentCallRecorder(RecordAgentCallUseCase record, TimeProvider clock, ILogger<AgentCallRecorder> logger)
    : NotesKeptApart(BoundedChannelFullMode.Wait)
{
    /// <summary>The operation of a call whose address is none of Foundry.</summary>
    public const string Unknown = "unknown";

    private const string Whose = "an agent";

    /// <summary>The longest name kept: nothing Foundry names is longer, and an agent chooses what it writes in an address.</summary>
    private const int LongestTarget = 200;

    /// <summary>The calls of one agent that may wait for the storage: past them, its next ones are not kept.</summary>
    private const int MostWaitingOfOne = 100;

    /// <summary>The time between two warnings that calls are lost.</summary>
    private static readonly TimeSpan BetweenWarnings = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<PersonAgent, int> waiting = new();
    private long lastWarned = long.MinValue;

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
        var (action, needed) = (ActionOf(context), PersonalTokenRoutes.NeededByAgent(context));
        context.Response.OnCompleted(() =>
        {
            var entry = new AgentHistoryEntry(new AgentCall(action, AgentResult.Of(held, needed, OutcomeOf(context.Response.StatusCode))), clock.GetUtcNow());
            KeepOf(agent, entry);
            return Task.CompletedTask;
        });
    }

    protected override void TellUnkept(string whose, string reason) => LogUnkept(logger, reason);

    /// <summary>Has this call kept by the worker, unless too many of this agent already wait.</summary>
    internal void KeepOf(PersonAgent agent, AgentHistoryEntry entry)
    {
        var taken = waiting.AddOrUpdate(agent, 1, (_, count) => count + 1) <= MostWaitingOfOne && Keep(Whose, stop =>
        {
            WaitsNoLonger(agent);
            return record.HandleAsync(new RecordAgentCallCommand(PassId.New(), agent, entry), stop);
        });
        if (!taken)
        {
            WaitsNoLonger(agent);
            TellLost();
        }
    }

    /// <summary>One call of this agent less waits; an agent of which none does is not remembered.</summary>
    private void WaitsNoLonger(PersonAgent agent)
    {
        if (waiting.AddOrUpdate(agent, 0, (_, count) => count - 1) <= 0)
        {
            waiting.TryRemove(new KeyValuePair<PersonAgent, int>(agent, 0));
        }
    }

    private void TellLost()
    {
        var (now, before) = (clock.GetUtcNow().UtcTicks, Interlocked.Read(ref lastWarned));
        if ((before == long.MinValue || now - before >= BetweenWarnings.Ticks) && Interlocked.CompareExchange(ref lastWarned, now, before) == before)
        {
            LogUnkept(logger, "too many calls wait for the storage");
        }
    }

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
