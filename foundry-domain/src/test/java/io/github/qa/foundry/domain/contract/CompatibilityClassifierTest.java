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
         "TYPE, REQUEST, REMOVED, BREAKING", "TYPE, REQUEST, ADDED, BREAKING", "TYPE, RESPONSE, REMOVED, BREAKING",
         "TYPE, RESPONSE, ADDED, RISKY", "NULLABLE, REQUEST, REMOVED, BREAKING", "NULLABLE, REQUEST, ADDED, COMPATIBLE",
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

      CompatibilityReport report = classifier.classify(shape("1.3.0", new ShapeFacts(List.of())),
            shape("1.3.0", new ShapeFacts(List.of(enumeration, value, type))));

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(enumeration, ChangeSign.ADDED), ChangeVerdict.BREAKING),
                  new ClassifiedChange(new ContractChange(type, ChangeSign.ADDED), ChangeVerdict.BREAKING)),
            report.changes().values());
   }

   @Test
   void theTypeOfANewRequestPropertyDoesNotMakeItBreaking() {
      ShapeFact property = new ShapeFact(REQUEST_FIELD, Facet.of(FacetKind.PROPERTY));
      ShapeFact type = new ShapeFact(REQUEST_FIELD, new Facet(FacetKind.TYPE, "object"));

      CompatibilityReport report = classifier.classify(shape("1.3.0", new ShapeFacts(List.of())),
            shape("1.3.0", new ShapeFacts(List.of(property, type))));

      assertEquals(
            List.of(new ClassifiedChange(new ContractChange(property, ChangeSign.ADDED), ChangeVerdict.COMPATIBLE)),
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
}
