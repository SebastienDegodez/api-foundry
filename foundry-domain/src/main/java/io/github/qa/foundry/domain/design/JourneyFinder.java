package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Finds the journeys a team's traffic correlates (E3.1, §14 H9), pure and
 * deterministic. Of the {@value #MOST_CALLS} most recent calls (the older ones
 * counted {@code call}), in the order they were kept, each one that matches an
 * operation of the contract belongs to the session of its correlation header's
 * value, else, when the rule falls back, of its trace id; a call with neither
 * is counted {@code uncorrelated}. At most {@value #MOST_SESSIONS} sessions
 * (the others counted {@code session}); consecutive calls of one operation are
 * one step; a session of one step is no journey ({@code single}). The sessions
 * that start with the same operation are one journey: the sequence most of them
 * follow is proposed, the sessions the header correlates first, then all, the
 * first observed on a tie, the others are its variants, at most
 * {@value #MOST_VARIANTS} (the others counted {@code variant}).
 */
public final class JourneyFinder {
   static final int MOST_CALLS = 10_000;
   static final int MOST_SESSIONS = 1_000;
   static final int MOST_VARIANTS = 10;
   private static final PathDecisions NO_DECISION = new PathDecisions(List.of());

   public Journeys find(WorkflowOperations operations, CorrelationRule rule, List<CorrelatedCall> calls) {
      OperationTemplates templates = new OperationTemplates(
            operations.operations().stream().map(WorkflowOperation::key).toList());
      Sessions sessions = new Sessions(rule);
      int older = Math.max(0, calls.size() - MOST_CALLS);
      calls.stream().skip(older).forEach(call -> templates.match(call.target(), NO_DECISION)
            .ifPresent(match -> sessions.add(call.marks(), match.operation())));
      SequencedMap<OperationKey, Tallies> journeys = new LinkedHashMap<>();
      List<Session> journeySessions = sessions.all().stream().filter(Session::journey).toList();
      journeySessions.forEach(
            session -> journeys.computeIfAbsent(session.steps().first(), first -> new Tallies()).count(session));
      List<Journey> found = journeys.values().stream().map(Tallies::journey).toList();
      return new Journeys(found,
            new WorkflowOmissions(List.of(new WorkflowOmission("call", older),
                  new WorkflowOmission("uncorrelated", sessions.uncorrelated()),
                  new WorkflowOmission("single", sessions.all().size() - journeySessions.size()),
                  new WorkflowOmission("session", sessions.unread()),
                  new WorkflowOmission("variant", journeys.values().stream().mapToInt(Tallies::unlisted).sum()))));
   }

   /** The sessions of the calls read, in the order their first call was kept. */
   private static final class Sessions {
      private final CorrelationRule rule;
      private final Ledger ledger = new Ledger();

      Sessions(CorrelationRule rule) {
         this.rule = rule;
      }

      void add(CallMarks marks, OperationKey operation) {
         key(marks).ifPresentOrElse(key -> ledger.call(key, operation), ledger::uncorrelated);
      }

      private Optional<SessionKey> key(CallMarks marks) {
         Optional<SessionKey> header = marks.header().map(value -> new SessionKey(CorrelationSource.HEADER, value));
         return header.or(() -> marks.trace().filter(trace -> rule.fallback() == TraceFallback.ON)
               .map(trace -> new SessionKey(CorrelationSource.TRACE, trace)));
      }

      List<Session> all() {
         return ledger.sessions();
      }

      int uncorrelated() {
         return ledger.count(Ledger.UNCORRELATED);
      }

      int unread() {
         return ledger.count(Ledger.UNREAD);
      }
   }

   /**
    * The sessions by key, at most {@value #MOST_SESSIONS}, and the calls left out:
    * uncorrelated, or of a session past the bound.
    */
   private static final class Ledger {
      static final int UNCORRELATED = 0;
      static final int UNREAD = 1;
      private final SequencedMap<SessionKey, Session> sessions = new LinkedHashMap<>();
      private final int[] counts = new int[2];

      void call(SessionKey key, OperationKey operation) {
         Optional.ofNullable(sessions.get(key)).or(() -> opened(key))
               .ifPresentOrElse(session -> session.call(operation), () -> counts[UNREAD]++);
      }

      void uncorrelated() {
         counts[UNCORRELATED]++;
      }

      int count(int kind) {
         return counts[kind];
      }

      List<Session> sessions() {
         return List.copyOf(sessions.values());
      }

      private Optional<Session> opened(SessionKey key) {
         return Optional.of(key).filter(room -> sessions.size() < MOST_SESSIONS)
               .map(room -> sessions.computeIfAbsent(room, Session::new));
      }
   }

   /** One session: what correlates it and the operations it called. */
   private static final class Session {
      private final SessionKey key;
      private final List<OperationKey> steps = new ArrayList<>();

      Session(SessionKey key) {
         this.key = key;
      }

      void call(OperationKey operation) {
         if (steps.isEmpty() || !steps.getLast().equals(operation)) {
            steps.add(operation);
         }
      }

      boolean journey() {
         return steps.size() > 1;
      }

      OperationSequence steps() {
         return new OperationSequence(steps);
      }

      CorrelationSource source() {
         return key.source();
      }
   }

   /**
    * The sequences of one journey, in the order first observed, and their
    * sessions.
    */
   private static final class Tallies {
      private final SequencedMap<OperationSequence, SessionTally> sequences = new LinkedHashMap<>();

      void count(Session session) {
         sequences.merge(session.steps(), SessionTally.of(session.source()), SessionTally::plus);
      }

      /**
       * The sequence most header sessions follow, then most sessions, the first
       * observed on a tie, and the others.
       */
      Journey journey() {
         List<ObservedSequence> ranked = ranked();
         return new Journey(ranked.getFirst(),
               new JourneyVariants(ranked.stream().skip(1).limit(MOST_VARIANTS).toList()));
      }

      int unlisted() {
         return Math.max(0, sequences.size() - 1 - MOST_VARIANTS);
      }

      private List<ObservedSequence> ranked() {
         return sequences.entrySet().stream().map(entry -> new ObservedSequence(entry.getKey(), entry.getValue()))
               .sorted(Comparator.comparingInt((ObservedSequence observed) -> observed.tally().header())
                     .thenComparingInt(observed -> observed.tally().sessions()).reversed())
               .toList();
      }
   }
}
