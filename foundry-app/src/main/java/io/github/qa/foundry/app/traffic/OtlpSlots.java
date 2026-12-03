package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.Map;

/**
 * The exports the OTLP receiver reads at once and the bytes they reserve (E2.1,
 * §11 Innocuité): at most {@code concurrent-exports} and
 * {@code in-flight-budget} in all, and for one team space at most half of each,
 * so that one team's Collector cannot keep the others out; a team space that
 * reads none may always read one, within the bounds of all.
 */
final class OtlpSlots {
   private final OtlpLimits limits;
   private final Map<TeamSpaceId, Held> held = new HashMap<>();

   OtlpSlots(OtlpLimits limits) {
      this.limits = limits;
   }

   /** Takes a slot and reserves its bytes for the team space, if they fit. */
   synchronized boolean take(TeamSpaceId teamSpaceId, long reservation) {
      Held all = all();
      Held team = held.getOrDefault(teamSpaceId, Held.NONE);
      if (all.exports() >= limits.concurrentExports() || all.bytes() + reservation > limits.inFlightBudget()) {
         return false;
      }
      if (team.exports() > 0 && (team.exports() >= limits.concurrentExports() / 2
            || team.bytes() + reservation > limits.inFlightBudget() / 2)) {
         return false;
      }
      held.put(teamSpaceId, team.plus(1, reservation));
      return true;
   }

   /** Frees the slot and the bytes the team space reserved. */
   synchronized void release(TeamSpaceId teamSpaceId, long reservation) {
      held.computeIfPresent(teamSpaceId, (team, kept) -> kept.exports() == 1 ? null : kept.plus(-1, -reservation));
   }

   /** The exports being read now, for the tests of the slots. */
   synchronized int exporting() {
      return all().exports();
   }

   private Held all() {
      return held.values().stream().reduce(Held.NONE, (one, other) -> one.plus(other.exports(), other.bytes()));
   }

   private record Held(int exports, long bytes) {
      static final Held NONE = new Held(0, 0);

      Held plus(int moreExports, long moreBytes) {
         return new Held(exports + moreExports, bytes + moreBytes);
      }
   }
}
