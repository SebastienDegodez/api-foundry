package io.github.qa.foundry.domain.contract;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * A schema referenced alone where the other shape offers alternatives (E1.14):
 * {@code $ref: Order} compared with {@code oneOf: [Order, Customer]} is the
 * alternative {@code Order}, so wrapping a schema in a {@code oneOf} adds an
 * alternative and removes nothing. Its facts move to the place of that
 * alternative; the facts of its owner (the property, its required flag) stay.
 */
final class ImplicitAlternatives {
   private final ShapeFacts other;

   ImplicitAlternatives(ShapeFacts other) {
      this.other = other;
   }

   /** These facts, each schema referenced alone moved to its alternative. */
   ShapeFacts aligned(ShapeFacts facts) {
      Map<FactPlace, ShapeFact> moves = moves(facts);
      if (moves.isEmpty()) {
         return facts;
      }
      return new ShapeFacts(
            Stream.concat(facts.values().stream().map(fact -> moved(fact, moves)), moves.values().stream()).toList());
   }

   /**
    * Where each schema referenced alone moves: from its place to the alternative
    * the other shape offers there under its name.
    */
   private Map<FactPlace, ShapeFact> moves(ShapeFacts facts) {
      Set<FactPlace> offering = parentsOfAlternatives(facts);
      Map<FactPlace, List<ShapeFact>> offered = other.values().stream()
            .filter(fact -> fact.facet().kind() == FacetKind.ALTERNATIVE)
            .collect(Collectors.groupingBy(fact -> fact.place().parent()));
      Map<FactPlace, ShapeFact> moves = new LinkedHashMap<>();
      facts.values().stream().filter(fact -> fact.facet().kind() == FacetKind.NAMED)
            .filter(named -> !offering.contains(named.place()))
            .filter(named -> named.place().enclosing().stream().noneMatch(moves::containsKey))
            .forEach(named -> offered.getOrDefault(named.place(), List.of()).stream()
                  .filter(alternative -> alternative.facet().value().equals(named.facet().value())).findFirst()
                  .ifPresent(alternative -> moves.put(named.place(), alternative)));
      return moves;
   }

   private static Set<FactPlace> parentsOfAlternatives(ShapeFacts facts) {
      return facts.values().stream().filter(fact -> fact.facet().kind() == FacetKind.ALTERNATIVE)
            .map(fact -> fact.place().parent()).collect(Collectors.toSet());
   }

   /** A fact of a schema that moves, at its new place; any other as it is. */
   private static ShapeFact moved(ShapeFact fact, Map<FactPlace, ShapeFact> moves) {
      return fact.place().enclosing().stream().filter(moves::containsKey).findFirst()
            .filter(from -> !from.equals(fact.place()) || fact.facet().kind().ofTheSchema())
            .map(from -> new ShapeFact(fact.place().relocated(from, moves.get(from).place()), fact.facet()))
            .orElse(fact);
   }
}
