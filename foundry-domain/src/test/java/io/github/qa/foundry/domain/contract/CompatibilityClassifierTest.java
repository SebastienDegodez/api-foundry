package io.github.qa.foundry.domain.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The table of {@code diff.classifier v1} (E1.14, PRD §8) and how a change
 * holds the facts under it. Each row is a fact removed or added in a request or
 * a response of {@code POST /orders}.
 */
class CompatibilityClassifierTest {
   private static final FactPlace CREATE = FactPlace.of(new OperationKey("POST /orders"));
   private static final FactPlace REQUEST_FIELD = CREATE.request().then("body").then("customer");
   private static final FactPlace RESPONSE_FIELD = CREATE.response("201").then("body").then("status");

   private final CompatibilityClassifier classifier = new CompatibilityClassifier();

   @ParameterizedTest
   @CsvSource({"OPERATION, REQUEST, REMOVED, BREAKING", "OPERATION, REQUEST, ADDED, COMPATIBLE",
         "RESPONSE, RESPONSE, REMOVED, BREAKING", "RESPONSE, RESPONSE, ADDED, RISKY",
         "PARAMETER, REQUEST, REMOVED, BREAKING", "PARAMETER, RESPONSE, ADDED, COMPATIBLE",
         "PROPERTY, REQUEST, ADDED, COMPATIBLE", "PROPERTY, RESPONSE, REMOVED, BREAKING",
         "REQUIRED, REQUEST, REMOVED, COMPATIBLE", "REQUIRED, REQUEST, ADDED, BREAKING",
         "REQUIRED, RESPONSE, REMOVED, BREAKING", "REQUIRED, RESPONSE, ADDED, COMPATIBLE",
         "TYPE, REQUEST, REMOVED, BREAKING", "TYPE, REQUEST, ADDED, COMPATIBLE", "TYPED, REQUEST, REMOVED, COMPATIBLE",
         "TYPED, REQUEST, ADDED, BREAKING", "TYPED, RESPONSE, REMOVED, BREAKING", "TYPED, RESPONSE, ADDED, RISKY",
         "BODY, REQUEST, REMOVED, BREAKING", "BODY, REQUEST, ADDED, COMPATIBLE", "BODY, RESPONSE, REMOVED, BREAKING",
         "BODY, RESPONSE, ADDED, COMPATIBLE", "UNRESOLVED, REQUEST, REMOVED, RISKY",
         "UNRESOLVED, REQUEST, ADDED, BREAKING", "UNRESOLVED, RESPONSE, REMOVED, RISKY",
         "UNRESOLVED, RESPONSE, ADDED, BREAKING", "TYPE, RESPONSE, REMOVED, BREAKING", "TYPE, RESPONSE, ADDED, RISKY",
         "NULLABLE, REQUEST, REMOVED, BREAKING", "NULLABLE, REQUEST, ADDED, COMPATIBLE",
         "NULLABLE, RESPONSE, REMOVED, COMPATIBLE", "NULLABLE, RESPONSE, ADDED, RISKY",
         "ENUMERATION, REQUEST, REMOVED, COMPATIBLE", "ENUMERATION, REQUEST, ADDED, BREAKING",
         "ENUMERATION, RESPONSE, REMOVED, RISKY", "ENUMERATION, RESPONSE, ADDED, COMPATIBLE",
         "ENUM_VALUE, REQUEST, REMOVED, BREAKING", "ENUM_VALUE, REQUEST, ADDED, COMPATIBLE",
         "ENUM_VALUE, RESPONSE, REMOVED, BREAKING", "ENUM_VALUE, RESPONSE, ADDED, RISKY",
         "ALTERNATIVE, REQUEST, REMOVED, BREAKING", "ALTERNATIVE, REQUEST, ADDED, COMPATIBLE",
         "ALTERNATIVE, RESPONSE, REMOVED, COMPATIBLE", "ALTERNATIVE, RESPONSE, ADDED, RISKY"})
   void eachFactIsClassifiedByItsKindItsFlowAndItsSign(FacetKind kind, MessageFlow flow, ChangeSign sign,
         ChangeVerdict verdict) {
      ShapeFact fact = new ShapeFact(place(flow), new Facet(kind, "PAID"));
      ShapeFacts with = new ShapeFacts(List.of(fact));
      ShapeFacts without = new ShapeFacts(List.of());

      CompatibilityReport report = sign == ChangeSign.REMOVED
            ? classifier.classify(shape("1.3.0", with), shape("1.3.0", without))
            : classifier.classify(shape("1.3.0", without), shape("1.3.0", with));

      assertEquals(List.of(new ClassifiedChange(new ContractChange(fact, sign), verdict)), report.changes().values());
      assertEquals(Compatibility.valueOf(verdict.name()), report.compatibility());
   }

   @Test
   void aRemovedPropertyHoldsTheFactsUnderItAndAtItsPlace() {
      FactPlace email = REQUEST_FIELD.then("email");
      ShapeFact property = new ShapeFact(email, Facet.of(FacetKind.PROPERTY));
      ShapeFacts current = new ShapeFacts(List.of(property, new ShapeFact(email, Facet.of(FacetKind.REQUIRED)),
            new ShapeFact(email.then("[]"), new Facet(FacetKind.TYPE, "string"))));

      CompatibilityReport report = classifier.classify(shape("1.3.0", current),
            shape("1.3.0", new ShapeFacts(List.of())));

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(property, ChangeSign.REMOVED), ChangeVerdict.BREAKING)),
            report.changes().values());
   }

   @Test
   void anEnumerationAddedToARequestHoldsItsValuesButNotItsType() {
      ShapeFact enumeration = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.ENUMERATION));
      ShapeFact value = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.ENUM_VALUE, "GOLD"));
      ShapeFact type = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.TYPE, "string"));
      ShapeFact typed = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.TYPED));

      CompatibilityReport report = classifier.classify(shape("1.3.0", new ShapeFacts(List.of())),
            shape("1.3.0", new ShapeFacts(List.of(enumeration, value, type, typed))));

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(enumeration, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(type, ChangeSign.ADDED), ChangeVerdict.BREAKING)),
            report.changes().values());
   }

   @Test
   void theTypeOfANewRequestPropertyDoesNotMakeItBreaking() {
      ShapeFact property = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.PROPERTY));
      ShapeFact type = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.TYPE, "object"));
      ShapeFact typed = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.TYPED));

      CompatibilityReport report = classifier.classify(shape("1.3.0", new ShapeFacts(List.of())),
            shape("1.3.0", new ShapeFacts(List.of(property, type, typed))));

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(property, ChangeSign.ADDED), ChangeVerdict.COMPATIBLE)),
            report.changes().values());
   }

   @Test
   void aTypeMoreWidensARequestAndNoTypeAtAllRelaxesIt() {
      ShapeFact typed = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.TYPED));
      ShapeFact string = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.TYPE, "string"));
      ShapeFact integer = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.TYPE, "integer"));
      ShapeContract stringOnly = new ShapeContract(typed, string);

      CompatibilityReport widened = classifier.classify(stringOnly.shape(),
            new ShapeContract(typed, string, integer).shape());
      CompatibilityReport relaxed = classifier.classify(stringOnly.shape(), new ShapeContract().shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(integer, ChangeSign.ADDED), ChangeVerdict.COMPATIBLE)),
            widened.changes().values());
      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(string, ChangeSign.REMOVED), ChangeVerdict.COMPATIBLE)),
            relaxed.changes().values());
   }

   @Test
   void aReferenceResolvedHoldsTheShapeItGivesAndIsRisky() {
      ShapeFact unresolved = new ShapeFact(REQUEST_FIELD,
            new Facet(FacetKind.UNRESOLVED, "#/components/schemas/Adress"));
      ShapeFact typed = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.TYPED));
      ShapeFact street = new ShapeFact(REQUEST_FIELD.then("street"), Facet.of(FacetKind.PROPERTY));
      ShapeFact required = new ShapeFact(RESPONSE_FIELD.then("street"), Facet.of(FacetKind.REQUIRED));

      CompatibilityReport report = classifier.classify(new ShapeContract(unresolved).shape(),
            new ShapeContract(typed, street, required).shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(unresolved, ChangeSign.REMOVED), ChangeVerdict.RISKY),
                  new ClassifiedChange(new ContractChange(required, ChangeSign.ADDED), ChangeVerdict.COMPATIBLE)),
            report.changes().values());
   }

   @Test
   void aReferenceResolvedToAShapeThatRequiresARequestFieldBreaks() {
      ShapeFact unresolved = new ShapeFact(REQUEST_FIELD,
            new Facet(FacetKind.UNRESOLVED, "#/components/schemas/Adress"));
      ShapeFact street = new ShapeFact(REQUEST_FIELD.then("street"), Facet.of(FacetKind.PROPERTY));
      ShapeFact required = new ShapeFact(REQUEST_FIELD.then("street"), Facet.of(FacetKind.REQUIRED));
      ShapeFact elsewhere = new ShapeFact(CREATE.request().then("body").then("note"), Facet.of(FacetKind.REQUIRED));

      CompatibilityReport report = classifier.classify(new ShapeContract(unresolved).shape(),
            new ShapeContract(street, required).shape());
      CompatibilityReport unrelated = classifier.classify(new ShapeContract(unresolved).shape(),
            new ShapeContract(elsewhere).shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(required, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(unresolved, ChangeSign.REMOVED), ChangeVerdict.RISKY)),
            report.changes().values());
      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(elsewhere, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(unresolved, ChangeSign.REMOVED), ChangeVerdict.RISKY)),
            unrelated.changes().values());
   }

   // A property and the reference at its place never hold each other: the
   // property removed or added is listed, with its unresolved reference
   @Test
   void aPropertyWithAnUnresolvedReferenceIsListedRemovedOrAdded() {
      FactPlace customer = RESPONSE_FIELD.parent().then("customer");
      ShapeFact property = new ShapeFact(customer, Facet.of(FacetKind.PROPERTY));
      ShapeFact unresolved = new ShapeFact(customer, new Facet(FacetKind.UNRESOLVED, "#/components/schemas/Custmer"));
      ShapeFact phone = new ShapeFact(REQUEST_FIELD.then("phone"), Facet.of(FacetKind.PROPERTY));
      ShapeFact required = new ShapeFact(REQUEST_FIELD.then("phone"), Facet.of(FacetKind.REQUIRED));
      ShapeFact dangling = new ShapeFact(REQUEST_FIELD.then("phone"),
            new Facet(FacetKind.UNRESOLVED, "#/components/schemas/Phnoe"));

      CompatibilityReport removed = classifier.classify(new ShapeContract(property, unresolved).shape(),
            new ShapeContract().shape());
      CompatibilityReport added = classifier.classify(new ShapeContract().shape(),
            new ShapeContract(phone, required, dangling).shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(property, ChangeSign.REMOVED), ChangeVerdict.BREAKING)),
            removed.changes().values());
      assertEquals(List.of(new ClassifiedChange(new ContractChange(phone, ChangeSign.ADDED), ChangeVerdict.BREAKING)),
            added.changes().values());
   }

   @Test
   void twoUnresolvedReferencesAtOnePlaceAreBothListed() {
      ShapeFact before = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.UNRESOLVED, "#/components/schemas/A"));
      ShapeFact after = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.UNRESOLVED, "#/components/schemas/B"));

      assertEquals(2, classifier.classify(new ShapeContract(before).shape(), new ShapeContract(after).shape()).changes()
            .values().size());
   }

   // $ref Order compared with oneOf [Order, Customer] is the alternative Order:
   // wrapping it adds Customer and removes nothing; the name is never compared
   @Test
   void aSchemaReferencedAloneIsTheAlternativeOfItsName() {
      FactPlace body = CREATE.response("201").then("body");
      ShapeFact owner = new ShapeFact(body, Facet.of(FacetKind.BODY));
      List<ShapeFact> plain = List.of(owner, new ShapeFact(body, new Facet(FacetKind.NAMED, "Order")),
            new ShapeFact(body, Facet.of(FacetKind.TYPED)),
            new ShapeFact(body.then("id"), Facet.of(FacetKind.PROPERTY)));
      FactPlace order = body.alternative("oneOf", "Order");
      FactPlace other = body.alternative("oneOf", "Customer");
      ShapeFact customer = new ShapeFact(other, new Facet(FacetKind.ALTERNATIVE, "Customer"));
      List<ShapeFact> wrapped = List.of(owner, new ShapeFact(order, new Facet(FacetKind.ALTERNATIVE, "Order")),
            new ShapeFact(order, new Facet(FacetKind.NAMED, "Order")), new ShapeFact(order, Facet.of(FacetKind.TYPED)),
            new ShapeFact(order.then("id"), Facet.of(FacetKind.PROPERTY)), customer,
            new ShapeFact(other, new Facet(FacetKind.NAMED, "Customer")),
            new ShapeFact(other.then("email"), Facet.of(FacetKind.PROPERTY)));

      CompatibilityReport report = classifier.classify(new ShapeContract(plain).shape(),
            new ShapeContract(wrapped).shape());
      CompatibilityReport renamed = classifier.classify(new ShapeContract(plain).shape(),
            new ShapeContract(plain.stream()
                  .map(fact -> fact.facet().kind() == FacetKind.NAMED
                        ? new ShapeFact(body, new Facet(FacetKind.NAMED, "Purchase"))
                        : fact)
                  .toList()).shape());

      assertEquals(List.of(new ClassifiedChange(new ContractChange(customer, ChangeSign.ADDED), ChangeVerdict.RISKY)),
            report.changes().values());
      assertEquals(Compatibility.UNCHANGED, renamed.compatibility());
      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(customer, ChangeSign.REMOVED), ChangeVerdict.COMPATIBLE)),
            classifier.classify(new ShapeContract(wrapped).shape(), new ShapeContract(plain).shape()).changes()
                  .values());
   }

   // Two changes that would hold each other at one place end, never loop
   @Test
   void twoHoldersAtOnePlaceAreClassifiedWithoutLooping() {
      FactPlace place = REQUEST_FIELD.then("payment");
      ShapeFact property = new ShapeFact(place, Facet.of(FacetKind.PROPERTY));
      ShapeFact alternative = new ShapeFact(place, new Facet(FacetKind.ALTERNATIVE, "Paypal"));

      CompatibilityReport report = classifier.classify(new ShapeContract().shape(),
            new ShapeContract(property, alternative).shape());

      assertEquals(1, report.changes().values().size());
      assertEquals(Compatibility.COMPATIBLE, report.compatibility());
   }

   // A field required inside an optional object breaks no client that leaves the
   // object out: under a reference resolved, only street is listed
   @Test
   void aFieldRequiredInAnOptionalObjectOfAResolvedShapeIsNotListed() {
      ShapeFact unresolved = new ShapeFact(REQUEST_FIELD,
            new Facet(FacetKind.UNRESOLVED, "#/components/schemas/Adress"));
      FactPlace street = REQUEST_FIELD.then("street");
      FactPlace geo = REQUEST_FIELD.then("geo");
      ShapeFact streetRequired = new ShapeFact(street, Facet.of(FacetKind.REQUIRED));
      ShapeContract resolved = new ShapeContract(new ShapeFact(street, Facet.of(FacetKind.PROPERTY)), streetRequired,
            new ShapeFact(geo, Facet.of(FacetKind.PROPERTY)),
            new ShapeFact(geo.then("lat"), Facet.of(FacetKind.PROPERTY)),
            new ShapeFact(geo.then("lat"), Facet.of(FacetKind.REQUIRED)));

      CompatibilityReport report = classifier.classify(new ShapeContract(unresolved).shape(), resolved.shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(streetRequired, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(unresolved, ChangeSign.REMOVED), ChangeVerdict.RISKY)),
            report.changes().values());
   }

   // Under a reference resolved, a field required through required properties
   // and array items is listed; one required in an alternative is not
   @Test
   void aFieldRequiredAllTheWayDownIsListedButNotOneOfAnAlternative() {
      ShapeFact unresolved = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.UNRESOLVED, "#/components/schemas/Lne"));
      FactPlace tags = REQUEST_FIELD.then("tags");
      FactPlace name = tags.then("[]").then("name");
      FactPlace card = REQUEST_FIELD.alternative("oneOf", "Card");
      ShapeFact tagsRequired = new ShapeFact(tags, Facet.of(FacetKind.REQUIRED));
      ShapeFact nameRequired = new ShapeFact(name, Facet.of(FacetKind.REQUIRED));
      ShapeContract resolved = new ShapeContract(new ShapeFact(tags, Facet.of(FacetKind.PROPERTY)), tagsRequired,
            new ShapeFact(name, Facet.of(FacetKind.PROPERTY)), nameRequired,
            new ShapeFact(card, new Facet(FacetKind.ALTERNATIVE, "Card")),
            new ShapeFact(card.then("number"), Facet.of(FacetKind.PROPERTY)),
            new ShapeFact(card.then("number"), Facet.of(FacetKind.REQUIRED)));

      CompatibilityReport report = classifier.classify(new ShapeContract(unresolved).shape(), resolved.shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(tagsRequired, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(nameRequired, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(unresolved, ChangeSign.REMOVED), ChangeVerdict.RISKY)),
            report.changes().values());
   }

   @Test
   void anAlternativeHoldsTheFactsOfItsOwnPlace() {
      FactPlace paypal = REQUEST_FIELD.alternative("oneOf", "Paypal");
      ShapeFact alternative = new ShapeFact(paypal, new Facet(FacetKind.ALTERNATIVE, "Paypal"));
      ShapeFact email = new ShapeFact(paypal.then("email"), Facet.of(FacetKind.PROPERTY));
      ShapeFact required = new ShapeFact(paypal.then("email"), Facet.of(FacetKind.REQUIRED));

      CompatibilityReport report = classifier.classify(new ShapeContract().shape(),
            new ShapeContract(alternative, email, required).shape());

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(alternative, ChangeSign.ADDED), ChangeVerdict.COMPATIBLE)),
            report.changes().values());
   }

   @Test
   void aChangeUnderAPlaceThatStaysIsListed() {
      ShapeFact property = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.PROPERTY));
      ShapeFact type = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.TYPE, "object"));

      CompatibilityReport report = classifier.classify(shape("1.3.0", new ShapeFacts(List.of(property, type))),
            shape("1.3.0", new ShapeFacts(List.of(property))));

      assertEquals(List.of(new ClassifiedChange(new ContractChange(type, ChangeSign.REMOVED), ChangeVerdict.BREAKING)),
            report.changes().values());
   }

   @Test
   void anAddedResponseHoldsNothingOfAnotherSignNorAnotherPlace() {
      ShapeFact gone = new ShapeFact(RESPONSE_FIELD, new Facet(FacetKind.ENUM_VALUE, "PAID"));
      ShapeFact response = new ShapeFact(CREATE.response("400"), Facet.of(FacetKind.RESPONSE));
      ShapeFact elsewhere = new ShapeFact(CREATE.response("4001"), Facet.of(FacetKind.RESPONSE));

      CompatibilityReport report = classifier.classify(shape("1.3", new ShapeFacts(List.of(gone))),
            shape("1.3", new ShapeFacts(List.of(response, elsewhere))));

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(gone, ChangeSign.REMOVED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(response, ChangeSign.ADDED), ChangeVerdict.RISKY),
                  new ClassifiedChange(new ContractChange(elsewhere, ChangeSign.ADDED), ChangeVerdict.RISKY)),
            report.changes().values());
      assertEquals(Optional.of(new ContractVersion("2.0")), report.suggested());
   }

   @Test
   void theSameShapeIsUnchangedAndCallsForAPatch() {
      ShapeFacts facts = new ShapeFacts(List.of(new ShapeFact(CREATE, Facet.of(FacetKind.OPERATION))));

      CompatibilityReport report = classifier.classify(shape("1.3.0", facts), shape("2.0.0", facts));

      assertEquals(List.of(Compatibility.UNCHANGED, Optional.of(new ContractVersion("1.3.1"))),
            List.of(report.compatibility(), report.suggested()));
      assertEquals("diff.classifier v1", CompatibilityClassifier.ALGORITHM.text());
   }

   @Test
   void aPlaceKnowsItsOperationItsPartAndItsLocation() {
      assertEquals(List.of("POST /orders", "201", List.of("body", "status"), MessageFlow.RESPONSE), List
            .of(RESPONSE_FIELD.operation(), RESPONSE_FIELD.part(), RESPONSE_FIELD.location(), RESPONSE_FIELD.flow()));
      assertEquals(List.of("", List.of(), MessageFlow.REQUEST),
            List.of(CREATE.part(), CREATE.location(), CREATE.flow()));
      assertEquals(false, RESPONSE_FIELD.encloses(CREATE));
      assertThrows(IllegalArgumentException.class, () -> new Facet(FacetKind.TYPE, null));
   }

   private static FactPlace place(MessageFlow flow) {
      if (flow == MessageFlow.REQUEST) {
         return REQUEST_FIELD;
      }
      return RESPONSE_FIELD;
   }

   private static ContractShape shape(String version, ShapeFacts facts) {
      return new ContractShape(new ContractVersion(version), facts);
   }

   /** A contract 1.3.0 of these facts. */
   private record ShapeContract(List<ShapeFact> facts) {
      ShapeContract(ShapeFact... facts) {
         this(List.of(facts));
      }

      ContractShape shape() {
         return new ContractShape(new ContractVersion("1.3.0"), new ShapeFacts(facts));
      }
   }
}
