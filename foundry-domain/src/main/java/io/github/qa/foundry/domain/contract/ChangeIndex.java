package io.github.qa.foundry.domain.contract;

import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;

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
      return change.fact().place().enclosing().stream().flatMap(place -> at(change.sign(), place).stream())
            .anyMatch(holder -> holder.holds(change));
   }

   /**
    * Its verdict, the worst of its own and of the required flag it holds at its
    * own place: a property added as required to a request breaks its clients, the
    * type of a new property does not.
    */
   public ChangeVerdict verdict(ContractChange change) {
      return at(change.sign(), change.fact().place()).stream().filter(change::holds)
            .filter(held -> held.fact().facet().kind() == FacetKind.REQUIRED).map(ContractChange::verdict)
            .reduce(change.verdict(), ChangeVerdict::worst);
   }

   private List<ContractChange> at(ChangeSign sign, FactPlace place) {
      return changes.getOrDefault(sign, Map.of()).getOrDefault(place, List.of());
   }
}
