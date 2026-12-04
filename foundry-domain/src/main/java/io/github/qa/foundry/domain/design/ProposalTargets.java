package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.CredentialName;
import java.util.List;
import java.util.Optional;
import java.util.Set;

/**
 * Where an observed value may be proposed (E4.7): the team's dictionaries, in
 * file-name order, and the values discarded for good. A value is proposed to
 * the first dictionary that targets its field by the rule of rank 3 of PRD §9,
 * unless that dictionary holds it already or the value was discarded; a
 * dictionary of credentials is never a target.
 */
public final class ProposalTargets {
   private final List<TargetDictionary> dictionaries;
   private final Set<TrafficValue> discarded;

   public ProposalTargets(List<ValueDictionary> dictionaries, Set<TrafficValue> discarded) {
      this.dictionaries = dictionaries.stream().filter(ProposalTargets::holdsNoCredential).map(TargetDictionary::of)
            .toList();
      this.discarded = Set.copyOf(discarded);
   }

   /**
    * A dictionary whose own field names a credential is never a target: a value of
    * the traffic never reaches it, whatever the field it was observed in (§11
    * Données).
    */
   private static boolean holdsNoCredential(ValueDictionary dictionary) {
      return !new CredentialName(dictionary.field()).isCredential();
   }

   /** The dictionary this value is proposed to; none when it is not. */
   Optional<ValueDictionary> dictionaryFor(TrafficValue value) {
      return Optional.of(value).filter(observed -> !discarded.contains(observed))
            .flatMap(observed -> dictionaries.stream().filter(target -> target.targets(observed)).findFirst())
            .filter(target -> !target.holds(value)).map(TargetDictionary::dictionary);
   }

   /** A dictionary and the values it holds, as written, looked up at once. */
   private record TargetDictionary(ValueDictionary dictionary, Set<String> held) {
      static TargetDictionary of(ValueDictionary dictionary) {
         return new TargetDictionary(dictionary, Set.copyOf(dictionary.entries().values()));
      }

      boolean targets(TrafficValue value) {
         return dictionary.targetsName(value.name());
      }

      boolean holds(TrafficValue value) {
         return held.contains(value.value());
      }
   }
}
