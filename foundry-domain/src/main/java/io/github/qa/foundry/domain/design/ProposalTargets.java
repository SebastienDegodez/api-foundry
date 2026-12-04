package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;

/**
 * Where an observed value may be proposed (E4.7): the team's dictionaries, in
 * file-name order, and the values discarded for good. A value is proposed to
 * the first dictionary that targets its field by the rule of rank 3 of PRD §9,
 * unless that dictionary holds it already or the value was discarded.
 */
public record ProposalTargets(List<ValueDictionary> dictionaries, Set<TrafficValue> discarded) {
   public ProposalTargets {
      dictionaries = List.copyOf(dictionaries);
      discarded = Set.copyOf(discarded);
   }

   /** The dictionary this value is proposed to; none when it is not. */
   Optional<ValueDictionary> dictionaryFor(TrafficValue value) {
      return Optional.of(value).filter(observed -> !discarded.contains(observed)).flatMap(
            observed -> dictionaries.stream().filter(dictionary -> dictionary.targetsName(observed.name())).findFirst())
            .filter(dictionary -> !dictionary.holds(value.value()));
   }
}
