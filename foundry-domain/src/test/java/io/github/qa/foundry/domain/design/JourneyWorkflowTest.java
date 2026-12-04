package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The workflow of a journey (E3.1, E3.3): its proposed sequence grounded as a
 * scenario's steps, its id and title from the operations, at most 20 steps, and
 * its document marked with what correlates it, never a value of the traffic
 * (§11 Données).
 */
class JourneyWorkflowTest {
   private static final WorkflowSource SOURCE = new WorkflowSource("order-api", "../order-api-1.3.yaml");
   private static final CorrelationRule RULE = new CorrelationRule(CorrelationHeader.of("x-tenant-journey"),
         TraceFallback.ON);

   private final WorkflowComposer composer = new WorkflowComposer();

   @Test
   void theProposedSequenceIsGroundedItsIdAndTitleFromItsOperations() {
      JourneyWorkflow journey = single(journeys(journey(CorrelationSource.HEADER, "POST /orders", "GET /orders/{id}")));

      ScenarioWorkflow workflow = journey.workflow();
      assertTrue(workflow.built());
      assertEquals(List.of("traffic-createorder", "createOrder → GET /orders/{id}"),
            List.of(workflow.heading().id().value(), workflow.heading().title().name()));
      assertEquals(List.of("POST /orders", "GET /orders/{id}"),
            workflow.steps().steps().stream().map(step -> step.heading().text()).toList());
      String document = flat(WorkflowDocument.of(workflow, SOURCE, WorkflowMark.journey(journey.journey(), RULE)));
      assertTrue(document.contains("x-foundry-correlation=x-tenant-journey"), document);
      assertFalse(document.contains("x-foundry-scenario"), document);
   }

   @Test
   void aJourneyOnlyTraceIdCorrelatesIsMarkedTraceId() {
      Journey journey = journey(CorrelationSource.TRACE, "POST /orders", "GET /orders/{id}");

      assertEquals(new WorkflowMark("x-foundry-correlation", "trace_id"), WorkflowMark.journey(journey, RULE));
   }

   @Test
   void twoJourneysOfOneIdAreTellApartAndAnOperationWithoutIdentifierNamesThemByItsKey() {
      List<JourneyWorkflow> workflows = composer.compose(
            journeys(journey(CorrelationSource.HEADER, "GET /orders/{id}", "POST /orders"),
                  journey(CorrelationSource.HEADER, "GET /orders/{id}", "GET /orders/{id}")),
            new LinkedContract(contract(), ProducerLinks.none()));

      assertEquals(List.of("traffic-get-orders-id", "traffic-get-orders-id-2"),
            workflows.stream().map(workflow -> workflow.workflow().heading().id().value()).toList());
   }

   @Test
   void aSequenceOfMoreThanTwentyStepsIsFlaggedAndNotBuilt() {
      String[] steps = IntStream.range(0, WorkflowComposer.MOST_STEPS + 1)
            .mapToObj(index -> index % 2 == 0 ? "POST /orders" : "GET /orders/{id}").toArray(String[]::new);

      ScenarioWorkflow workflow = single(journeys(journey(CorrelationSource.HEADER, steps))).workflow();

      assertFalse(workflow.built());
      assertEquals(WorkflowComposer.MOST_STEPS + 1, workflow.steps().steps().size());
      assertEquals(new FlaggedStep(StepFlag.TOO_MANY_STEPS, String.valueOf(WorkflowComposer.MOST_STEPS + 1)),
            workflow.steps().steps().getLast().verdict());
   }

   private JourneyWorkflow single(Journeys journeys) {
      List<JourneyWorkflow> workflows = composer.compose(journeys,
            new LinkedContract(contract(), ProducerLinks.none()));
      assertEquals(1, workflows.size());
      return workflows.getFirst();
   }

   private static Journeys journeys(Journey... journeys) {
      return new Journeys(List.of(journeys), new WorkflowOmissions(List.of()));
   }

   private static Journey journey(CorrelationSource source, String... operations) {
      return new Journey(
            new ObservedSequence(new OperationSequence(Stream.of(operations).map(OperationKey::new).toList()),
                  source == CorrelationSource.HEADER ? new SessionTally(3, 0) : new SessionTally(0, 3)),
            new JourneyVariants(List.of()));
   }

   private static String flat(WorkflowDocument document) {
      return flat("", document.mapping()).collect(Collectors.joining("\n"));
   }

   private static Stream<String> flat(String at, DocumentNode node) {
      return switch (node) {
         case DocumentMapping mapping ->
            mapping.entries().entrySet().stream().flatMap(entry -> flat(at + "/" + entry.getKey(), entry.getValue()));
         case DocumentSequence sequence -> sequence.elements().stream().flatMap(element -> flat(at + "[]", element));
         case DocumentText text -> Stream.of(at.substring(at.lastIndexOf('/') + 1) + "=" + text.value());
         default -> Stream.of(at + "=" + node);
      };
   }

   private static WorkflowContract contract() {
      return new WorkflowContract(SOURCE,
            new WorkflowOperations(List.of(
                  operation("POST /orders", Optional.of("createOrder"), List.of(),
                        List.of(new ContractLink(
                              new LinkTarget(Optional.empty(), Optional.of(new OperationKey("GET /orders/{id}"))),
                              List.of(new LinkParameter("id", "$response.body#/id"))))),
                  operation("GET /orders/{id}", Optional.empty(),
                        List.of(new DeclaredParameter("id", ParameterPlace.PATH)),
                        List.of(new ContractLink(
                              new LinkTarget(Optional.empty(), Optional.of(new OperationKey("GET /orders/{id}"))),
                              List.of(new LinkParameter("id", "$response.body#/id"))))))));
   }

   private static WorkflowOperation operation(String key, Optional<String> identifier,
         List<DeclaredParameter> parameters, List<ContractLink> links) {
      return new WorkflowOperation(new OperationKey(key), new OperationFacts(
            new OperationAddress(identifier, new DeclaredParameters(parameters)),
            new OperationBehaviour(
                  new OperationAnswer(Optional.of(new SuccessStatus(key.startsWith("POST") ? 201 : 200)),
                        new AnswerTerms(new EnumeratedFields(List.of()), new ContractLinks(links))),
                  new NamedExamples(List.of(
                        new NamedExample("lu", new ExampleScalars(new LinkedHashMap<>(), new LinkedHashMap<>())))))));
   }
}
