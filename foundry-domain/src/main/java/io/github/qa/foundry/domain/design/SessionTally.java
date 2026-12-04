package io.github.qa.foundry.domain.design;

/**
 * How many sessions follow a sequence, counted apart by what correlates them:
 * the header, or the trace id alone (§14 H9).
 */
public record SessionTally(int header, int trace) {
   /** The tally of one session correlated by this source. */
   static SessionTally of(CorrelationSource source) {
      return source == CorrelationSource.HEADER ? new SessionTally(1, 0) : new SessionTally(0, 1);
   }

   /** Both tallies together. */
   SessionTally plus(SessionTally other) {
      return new SessionTally(header + other.header, trace + other.trace);
   }

   /** Every session that follows the sequence. */
   public int sessions() {
      return header + trace;
   }

   /** What correlates the sequence: the header when one session carries it. */
   public CorrelationSource correlation() {
      return header > 0 ? CorrelationSource.HEADER : CorrelationSource.TRACE;
   }
}
