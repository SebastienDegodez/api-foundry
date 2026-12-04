package io.github.qa.foundry.domain.traffic;

import java.time.Instant;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;

/**
 * What a team space received, in arrival order: the exchanges and the counts of
 * its reception report (E2.7). Raw traffic never leaves it for a repository
 * (§11 Données).
 */
public final class TrafficHistory {
   private final List<ReceivedTraffic> receptions;

   public TrafficHistory(List<ReceivedTraffic> receptions) {
      this.receptions = List.copyOf(receptions);
   }

   public static TrafficHistory empty() {
      return new TrafficHistory(List.of());
   }

   /** The receptions a retention still keeps at that moment (§11 Données). */
   public TrafficHistory keptSince(Instant oldest) {
      return new TrafficHistory(receptions.stream().filter(reception -> reception.keptSince(oldest)).toList());
   }

   /** Its exchanges, in arrival order. */
   public Exchanges exchanges() {
      return new Exchanges(receptions.stream().flatMap(received -> received.reception().exchanges().stream()).toList());
   }

   /** How many spans it ignored. */
   public int ignoredCount() {
      return receptions.stream().mapToInt(received -> received.reception().ignored().count()).sum();
   }

   /** When it first received an export it still keeps, if ever. */
   public Optional<Instant> firstReceivedAt() {
      return receptions.stream().map(ReceivedTraffic::receivedAt).min(Comparator.naturalOrder());
   }

   /** When it last received an export, if ever. */
   public Optional<Instant> lastReceivedAt() {
      return receptions.stream().map(ReceivedTraffic::receivedAt).max(Comparator.naturalOrder());
   }
}
