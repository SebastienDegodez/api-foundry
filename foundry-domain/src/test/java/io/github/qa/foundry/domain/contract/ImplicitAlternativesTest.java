package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;
import org.junit.jupiter.api.Test;

/**
 * A schema referenced alone, compared with the alternatives the other shape
 * offers at its place, is the alternative of its name (E1.14).
 */
class ImplicitAlternativesTest {
   private static final FactPlace BODY = FactPlace.of(new OperationKey("POST /orders")).request().then("body");
   private static final FactPlace ORDER = BODY.alternative("oneOf", "Order");
   private static final ShapeFact OWNER = new ShapeFact(BODY, Facet.of(FacetKind.BODY));
   private static final ShapeFact REQUIRED = new ShapeFact(BODY, Facet.of(FacetKind.REQUIRED));
   private static final ShapeFact OFFERED = new ShapeFact(ORDER, new Facet(FacetKind.ALTERNATIVE, "Order"));

   @Test
   void aSchemaMovesToTheAlternativeOfItsNameAndItsOwnerStays() {
      ShapeFacts plain = facts(OWNER, REQUIRED, named(BODY, "Order"), fact(BODY, FacetKind.TYPED),
            fact(BODY, FacetKind.NULLABLE), fact(BODY.then("id"), FacetKind.PROPERTY));
      ShapeFacts wrapper = facts(OWNER, fact(BODY, FacetKind.TYPED), OFFERED);

      assertEquals(
            Set.of(OWNER, REQUIRED, named(ORDER, "Order"), fact(ORDER, FacetKind.TYPED), fact(BODY, FacetKind.TYPED),
                  fact(ORDER, FacetKind.NULLABLE), fact(ORDER.then("id"), FacetKind.PROPERTY), OFFERED),
            Set.copyOf(new ImplicitAlternatives(wrapper).aligned(plain).values()));
   }

   @Test
   void onlyTheOuterSchemaMoves() {
      FactPlace items = BODY.then("items");
      FactPlace line = items.alternative("anyOf", "Line");
      ShapeFacts plain = facts(named(BODY, "Order"), named(items, "Line"), fact(items, FacetKind.PROPERTY));
      ShapeFacts other = facts(OFFERED, new ShapeFact(line, new Facet(FacetKind.ALTERNATIVE, "Line")));

      assertEquals(
            Set.of(named(ORDER, "Order"), named(ORDER.then("items"), "Line"),
                  fact(ORDER.then("items"), FacetKind.PROPERTY), OFFERED),
            Set.copyOf(new ImplicitAlternatives(other).aligned(plain).values()));
   }

   @Test
   void aSchemaStaysWhenItHasAlternativesItselfOrNoneIsOfferedUnderItsName() {
      ShapeFacts offering = facts(named(BODY, "Order"), OFFERED);
      ShapeFacts other = facts(OFFERED,
            new ShapeFact(BODY.alternative("oneOf", "Customer"), new Facet(FacetKind.ALTERNATIVE, "Customer")));
      ShapeFacts customer = facts(named(BODY, "Customer"), fact(BODY, FacetKind.TYPED));
      ShapeFacts namedOnly = facts(named(BODY.alternative("oneOf", "Purchase"), "Purchase"));
      ShapeFacts purchase = facts(named(BODY, "Purchase"));

      assertEquals(offering, new ImplicitAlternatives(other).aligned(offering));
      assertEquals(customer, new ImplicitAlternatives(facts(OFFERED)).aligned(customer));
      assertEquals(purchase, new ImplicitAlternatives(namedOnly).aligned(purchase));
   }

   private static ShapeFacts facts(ShapeFact... facts) {
      return new ShapeFacts(List.of(facts));
   }

   private static ShapeFact named(FactPlace place, String name) {
      return new ShapeFact(place, new Facet(FacetKind.NAMED, name));
   }

   private static ShapeFact fact(FactPlace place, FacetKind kind) {
      return new ShapeFact(place, Facet.of(kind));
   }
}
