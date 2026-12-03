package io.github.qa.foundry.domain.contract;

import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * The changes of a classification by sign and place (E1.14), so that the
 * changes that may hold one are found among those at the places enclosing it,
 * never by comparing every change with every other. A change is held by a
 * change that is listed itself: a field required under a reference resolved is
 * listed, though the property it belongs to is held by the reference.
 */
public final class ChangeIndex {
   private final Map<ChangeSign, Map<FactPlace, List<ContractChange>>> changes;
   private final Map<ContractChange, Boolean> held = new HashMap<>();

   private ChangeIndex(Map<ChangeSign, Map<FactPlace, List<ContractChange>>> changes) {
      this.changes = changes;
   }

   public static ChangeIndex of(List<ContractChange> changes) {
      return new ChangeIndex(changes.stream().collect(
            Collectors.groupingBy(ContractChange::sign, Collectors.groupingBy(change -> change.fact().place()))));
   }

   /** Whether a change that is listed holds this one. */
   public boolean held(ContractChange change) {
      Boolean known = held.get(change);
      if (known != null) {
         return known;
      }
      boolean holdsIt = change.fact().place().enclosing().stream()
            .flatMap(place -> Stream.of(ChangeSign.values()).flatMap(sign -> at(sign, place).stream()))
            .anyMatch(holder -> holder.holds(change) && !held(holder));
      held.put(change, holdsIt);
      return holdsIt;
   }

   /**
    * Its verdict: its own, or the one of the fact it holds at its own place that
    * decides it (a type added where there was none constrains a request, one more
    * widens it), then the worst of that and of the required flag it holds at its
    * own place: a property added as required to a request breaks its clients, the
    * type of a new property does not.
    */
   public ChangeVerdict verdict(ContractChange change) {
      List<ContractChange> heldHere = at(change.sign(), change.fact().place()).stream().filter(change::holds).toList();
      ChangeVerdict own = heldHere.stream()
            .filter(fact -> change.fact().facet().kind().decidedBy(fact.fact().facet().kind()))
            .map(ContractChange::verdict).findFirst().orElse(change.verdict());
      return heldHere.stream().filter(fact -> fact.fact().facet().kind() == FacetKind.REQUIRED)
            .map(ContractChange::verdict).reduce(own, ChangeVerdict::worst);
   }

   private List<ContractChange> at(ChangeSign sign, FactPlace place) {
      return changes.getOrDefault(sign, Map.of()).getOrDefault(place, List.of());
   }
}
