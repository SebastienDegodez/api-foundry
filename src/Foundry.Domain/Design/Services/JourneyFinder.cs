using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Finds the journeys a team's traffic correlates (E3.1, §14 H9), pure and deterministic. Of the <see cref="MostCalls"/>
/// most recent calls (the older ones counted <c>call</c>), in the order they were kept, each one that matches an operation
/// of the contract belongs to the session of its correlation header's value, else, when the rule falls back, of its trace
/// id; a call with neither is counted <c>uncorrelated</c>. At most <see cref="MostSessions"/> sessions (the others counted
/// <c>session</c>); consecutive calls of one operation are one step; a session of one step is no journey (<c>single</c>).
/// The sessions that start with the same operation are one journey: the sequence most of them follow is proposed, the
/// sessions the header correlates first, then all, the first observed on a tie; the others are its variants, at most
/// <see cref="MostVariants"/> (the others counted <c>variant</c>).
/// </summary>
public static class JourneyFinder
{
    internal const int MostCalls = 10_000;
    internal const int MostSessions = 1_000;
    internal const int MostVariants = 10;

    public static Journeys Find(WorkflowOperations operations, CorrelationRule rule, IReadOnlyList<CorrelatedCall> calls)
    {
        var templates = new OperationTemplates(operations.Operations.Select(operation => operation.Key));
        var noDecision = new PathDecisions([]);
        var ledger = new SessionLedger();
        var older = Math.Max(0, calls.Count - MostCalls);
        foreach (var call in calls.Skip(older))
        {
            ledger.Call(Key(call.Marks, rule), templates.Match(call.Target, noDecision)?.Operation);
        }

        var journeySessions = ledger.Sessions().Where(session => session.Journey()).ToList();
        var journeys = new OrderedDictionary<OperationKey, SequenceTallies>();
        foreach (var session in journeySessions)
        {
            Tallies(journeys, session.Steps().First()).Count(session);
        }

        return new Journeys(
            journeys.Values.Select(tallies => tallies.Journey()),
            new WorkflowOmissions(
            [
                new WorkflowOmission("call", older),
                new WorkflowOmission("uncorrelated", ledger.Uncorrelated),
                new WorkflowOmission("single", ledger.Sessions().Count - journeySessions.Count),
                new WorkflowOmission("session", ledger.Unread),
                new WorkflowOmission("variant", journeys.Values.Sum(tallies => tallies.Unlisted())),
            ]));
    }

    /// <summary>The session of a call: its header's value, else its trace id when the rule falls back; none without either.</summary>
    private static SessionKey? Key(CallMarks marks, CorrelationRule rule)
    {
        if (marks.Header is not null)
        {
            return new SessionKey(CorrelationSource.Header, marks.Header);
        }

        return marks.Trace is not null && rule.Fallback == TraceFallback.On ? new SessionKey(CorrelationSource.Trace, marks.Trace) : null;
    }

    private static SequenceTallies Tallies(OrderedDictionary<OperationKey, SequenceTallies> journeys, OperationKey first)
    {
        if (!journeys.TryGetValue(first, out var tallies))
        {
            tallies = new SequenceTallies();
            journeys[first] = tallies;
        }

        return tallies;
    }

    /// <summary>
    /// The sessions by key, in the order their first call was kept, at most <see cref="MostSessions"/>, and the calls left
    /// out: uncorrelated, or of a session past the bound.
    /// </summary>
    private sealed class SessionLedger
    {
        private readonly OrderedDictionary<SessionKey, Session> sessions = [];
        private readonly int[] skipped = new int[2];

        internal int Uncorrelated => skipped[0];

        internal int Unread => skipped[1];

        /// <summary>A call of this session, of this operation; a call no operation matches is not read.</summary>
        internal void Call(SessionKey? key, OperationKey? operation)
        {
            if (operation is null)
            {
                return;
            }

            if (key is null)
            {
                skipped[0]++;
                return;
            }

            if (sessions.TryGetValue(key, out var session))
            {
                session.Call(operation);
                return;
            }

            if (sessions.Count >= MostSessions)
            {
                skipped[1]++;
                return;
            }

            sessions[key] = new Session(key.Source, operation);
        }

        internal IReadOnlyList<Session> Sessions() => [.. sessions.Values];
    }

    /// <summary>One session: what correlates it and the operations it called, a repeated call one step.</summary>
    private sealed class Session
    {
        private readonly CorrelationSource source;
        private readonly List<OperationKey> steps;

        internal Session(CorrelationSource source, OperationKey first)
        {
            this.source = source;
            steps = [first];
        }

        internal CorrelationSource Source => source;

        internal void Call(OperationKey operation)
        {
            if (!steps[^1].Equals(operation))
            {
                steps.Add(operation);
            }
        }

        internal bool Journey() => steps.Count > 1;

        internal OperationSequence Steps() => new(steps);
    }

    /// <summary>The sequences of one journey, in the order first observed, and their sessions.</summary>
    private sealed class SequenceTallies
    {
        private readonly OrderedDictionary<OperationSequence, SessionTally> sequences = [];

        internal void Count(Session session)
        {
            var steps = session.Steps();
            var tally = SessionTally.Of(session.Source);
            sequences[steps] = sequences.TryGetValue(steps, out var counted) ? counted.Plus(tally) : tally;
        }

        /// <summary>The sequence most header sessions follow, then most sessions, the first observed on a tie, and the others.</summary>
        internal Journey Journey()
        {
            var ranked = sequences.Select(entry => new ObservedSequence(entry.Key, entry.Value))
                .OrderByDescending(observed => observed.Tally.Header)
                .ThenByDescending(observed => observed.Tally.Sessions())
                .ToList();
            return new Journey(ranked[0], new JourneyVariants(ranked.Skip(1).Take(MostVariants)));
        }

        internal int Unlisted() => Math.Max(0, sequences.Count - 1 - MostVariants);
    }
}
