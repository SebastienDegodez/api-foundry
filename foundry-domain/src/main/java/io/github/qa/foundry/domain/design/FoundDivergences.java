package io.github.qa.foundry.domain.design;

import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;
import java.util.stream.Stream;

/**
 * The divergences of one operation (E2.9): the first {@value #MOST_LISTED} to
 * appear listed, each with its tally; the others counted, at most
 * {@value #MOST_COUNTED}, so that what is kept stays bounded whatever the
 * traffic (§11 Données).
 */
final class FoundDivergences {
   static final int MOST_LISTED = 50;
   static final int MOST_COUNTED = 1_000;

   private final SequencedMap<DivergenceKey, DivergenceTally> listed = new LinkedHashMap<>();
   private final Set<DivergenceKey> unlisted = new HashSet<>();

   void add(Finding finding, Optional<String> trace) {
      DivergenceKey key = finding.key();
      if (listed.containsKey(key) || listed.size() < MOST_LISTED) {
         listed.computeIfAbsent(key, found -> new DivergenceTally(finding.detail().declared())).add(finding.detail(),
               trace);
         return;
      }
      if (unlisted.size() < MOST_COUNTED) {
         unlisted.add(key);
      }
   }

   List<ListedDivergence> listed() {
      return listed.entrySet().stream().map(found -> new ListedDivergence(found.getKey(), found.getValue())).toList();
   }

   int unlisted() {
      return unlisted.size();
   }

   boolean any() {
      return !listed.isEmpty();
   }

   /** Breaking when one of them is, listed or not; none without divergence. */
   Optional<DivergenceImpact> impact() {
      return Stream.concat(listed.sequencedKeySet().stream(), unlisted.stream()).map(key -> key.rule().impact())
            .reduce(DivergenceImpact::worst);
   }
}
