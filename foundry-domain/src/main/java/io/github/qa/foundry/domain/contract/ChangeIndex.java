package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The changes of a classification by sign and place (E1.14), so that the
 * changes that may hold one are found among those at the places enclosing it,
 * never by comparing every change with every other.
 */
public record ChangeIndex(Map<ChangeSign, Map<FactPlace, List<ContractChange>>> changes) {
   public static ChangeIndex of(List<ContractChange> changes) {
      return new ChangeIndex(changes.stream().collect(
            Collectors.groupingBy(ContractChange::sign, Collectors.groupingBy(change -> change.fact().place()))));
   }

   /** Whether another change holds this one. */
   public boolean held(ContractChange change) {
      return change.fact().place().enclosing().stream()
            .flatMap(place -> Stream.of(ChangeSign.values()).flatMap(sign -> at(sign, place).stream()))
            .anyMatch(holder -> holder.holds(change));
   }

   /**
    * Its verdict: its own, or the one of the fact it holds at its own place that
    * decides it (a type added where there was none constrains a request, one more
    * widens it), then the worst of that and of the required flags it holds: at its
    * own place (a property added as required to a request breaks its clients, the
    * type of a new property does not), or anywhere under it for a reference
    * resolved (a shape that now requires a field of a request breaks its clients).
    */
   public ChangeVerdict verdict(ContractChange change) {
      List<ContractChange> held = heldBy(change);
      ChangeVerdict own = held.stream()
            .filter(fact -> change.fact().facet().kind().decidedBy(fact.fact().facet().kind()))
            .map(ContractChange::verdict).findFirst().orElse(change.verdict());
      return held.stream().filter(fact -> fact.fact().facet().kind() == FacetKind.REQUIRED).map(ContractChange::verdict)
            .reduce(own, ChangeVerdict::worst);
   }

   private List<ContractChange> heldBy(ContractChange change) {
      if (change.fact().facet().kind().holdsEitherSign()) {
         return changes.values().stream().flatMap(places -> places.values().stream()).flatMap(List::stream)
               .filter(change::holds).toList();
      }
      return at(change.sign(), change.fact().place()).stream().filter(change::holds).toList();
   }

   private List<ContractChange> at(ChangeSign sign, FactPlace place) {
      return changes.getOrDefault(sign, Map.of()).getOrDefault(place, List.of());
   }
}
