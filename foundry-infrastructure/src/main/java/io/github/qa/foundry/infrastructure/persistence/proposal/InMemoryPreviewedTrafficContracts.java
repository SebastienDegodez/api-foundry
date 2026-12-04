package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.proposal.port.PreviewedTrafficContracts;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.Iterator;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The previews of contracts consolidated from traffic, kept in the replica's
 * memory by team space and digest (§11 Isolation), never written to disk (§11
 * Données). Each is kept {@code time}, at most {@code perTeam} for one team
 * space and {@code allCharacters} characters of documents for all of them, the
 * oldest forgotten first, so that previews cannot exhaust the replica's memory
 * (§11 Innocuité). The last preview is kept even alone over the bound: the
 * consolidation already bounds one document.
 */
public final class InMemoryPreviewedTrafficContracts implements PreviewedTrafficContracts {
   private final Map<Key, Kept> kept = new LinkedHashMap<>();
   private final Clock clock;
   private final Bounds bounds;

   public InMemoryPreviewedTrafficContracts(Clock clock, Duration time, int perTeam, long allCharacters) {
      this.clock = clock;
      this.bounds = new Bounds(time, perTeam, allCharacters);
   }

   @Override
   public synchronized void keep(TeamSpaceId teamSpaceId, String digest, ConsolidatedContract contract) {
      Instant now = clock.instant();
      forgetExpired(now);
      Key key = new Key(teamSpaceId, digest);
      kept.remove(key);
      kept.put(key, new Kept(contract, now));
      forgetOldest(teamSpaceId);
   }

   @Override
   public synchronized Optional<ConsolidatedContract> previewed(TeamSpaceId teamSpaceId, String digest) {
      forgetExpired(clock.instant());
      return Optional.ofNullable(kept.get(new Key(teamSpaceId, digest))).map(Kept::contract);
   }

   private void forgetExpired(Instant now) {
      kept.values().removeIf(preview -> !preview.keptAt().plus(bounds.time()).isAfter(now));
   }

   private void forgetOldest(TeamSpaceId teamSpaceId) {
      long team = kept.keySet().stream().filter(key -> key.teamSpaceId().equals(teamSpaceId)).count();
      Iterator<Key> oldest = kept.keySet().iterator();
      while (team > bounds.perTeam()) {
         if (oldest.next().teamSpaceId().equals(teamSpaceId)) {
            oldest.remove();
            team--;
         }
      }
      long characters = kept.values().stream().mapToLong(preview -> preview.contract().document().length()).sum();
      Iterator<Kept> first = kept.values().iterator();
      while (characters > bounds.allCharacters() && kept.size() > 1) {
         characters -= first.next().contract().document().length();
         first.remove();
      }
   }

   private record Key(TeamSpaceId teamSpaceId, String digest) {
   }

   private record Kept(ConsolidatedContract contract, Instant keptAt) {
   }

   private record Bounds(Duration time, long perTeam, long allCharacters) {
   }
}
