package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.design.ScenarioMappings.PatternMapping;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The composition of Arazzo workflows from Gherkin scenarios (E3.1 to E3.4):
 * each step grounded in the contract or flagged, the links that chain the
 * identifiers, the example chosen coherent with the earlier steps, the bounds
 * on hostile inputs and the document written.
 */
class WorkflowComposerTest {
   private static final String FEATURE = "features/order-flow.feature";
   private static final WorkflowSource SOURCE = new WorkflowSource("order-api", "../order-api-1.3.yaml");

   private final WorkflowComposer composer = new WorkflowComposer();

   @Test
   void theStepsAreGroundedChainedByTheLinksAndTheirExamplesAgree() {
      ScenarioWorkflow workflow = single(compose(List.of(scenario("Payer une commande", "Claire crée une commande",
            "Claire paie la commande", "Claire relit la commande au statut PAID")), orderPatterns(), orderApi()));

      assertTrue(workflow.built());
      assertEquals("payer-une-commande", workflow.heading().id().value());
      assertEquals("arazzo/payer-une-commande.arazzo.yaml", workflow.heading().id().file());
      List<GroundedStep> steps = grounded(workflow);
      assertEquals(List.of("createOrder", "payOrder", "getOrder"),
            steps.stream().map(step -> step.call().id().value()).toList());
      assertEquals(List.of("commande-creee", "paiement-accepte", "commande-payee"),
            steps.stream().map(step -> step.call().example().example().name()).toList());
      assertEquals(List.of("$statusCode == 200", "$response.body#/status == 'PAID'"),
            steps.get(2).wiring().criteria().conditions());
      ChainedInput input = steps.get(2).wiring().inputs().inputs().getFirst();
      assertEquals(List.of("orderId", "createOrder", "orderId", "$response.body#/id"), List.of(input.parameter().name(),
            input.output().producer().value(), input.output().name(), input.output().expression()));
      assertEquals(List.of("orderId"),
            workflow.steps().outputs(new StepId("createOrder")).stream().map(LinkedOutput::name).toList());
      assertEquals(List.of(), workflow.steps().outputs(new StepId("getOrder")));
   }

   @Test
   void eachStepTheContractCannotGroundIsFlaggedAndTheWorkflowIsNotBuilt() {
      WorkflowContract contract = contract(
            operation("POST /orders", "createOrder", 201,
                  List.of(example("commande-creee", Map.of(), Map.of("/id", "A"))), List.of(),
                  List.of(link("getOrder", "orderId", "$response.body#/id"))),
            operation("GET /orders/{orderId}", "getOrder", 200,
                  List.of(example("lue", Map.of("orderId", "B"), Map.of("/status", "PAID"))),
                  List.of(new EnumeratedField("status", List.of("CREATED", "PAID"))), List.of()),
            operation("DELETE /orders/{orderId}", "cancelOrder", 0, List.of(), List.of(), List.of()),
            operation("GET /payments/{paymentId}", "getPayment", 200, List.of(), List.of(), List.of()),
            operation("GET /health", "health", 200,
                  List.of(example("12345678-1234-1234-1234-123456789012", Map.of(), Map.of())), List.of(), List.of()));
      StepPatterns patterns = patterns(Map.of("Claire crée une commande", "POST /orders",
            "Claire relit la commande au statut {status}", "GET /orders/{orderId}", "Claire annule la commande",
            "DELETE /orders/{orderId}", "Claire relit le paiement", "GET /payments/{paymentId}", "Claire sonde",
            "GET /health", "Claire expédie", "POST /shipments"));

      ScenarioWorkflow workflow = single(
            compose(
                  List.of(scenario("Tout", "Claire crée une commande", "Claire relit la commande au statut LIVREE",
                        "Claire relit la commande au statut PAID", "Claire annule la commande",
                        "Claire relit le paiement", "Claire sonde", "Claire expédie", "Claire danse")),
                  patterns, contract));

      assertFalse(workflow.built());
      assertEquals(List.of("", "CriterionOutsideContract status", "NoCoherentExample GET /orders/{orderId}",
            "NoSuccessResponse DELETE /orders/{orderId}", "UnchainedParameter paymentId", "NoExample GET /health",
            "NoOperation POST /shipments", "NoOperation "), flags(workflow));
   }

   @Test
   void aLinkFeedsOnlyItsParameterThroughAResponseExpressionAndAnOutputNameKeepsOneExpression() {
      WorkflowContract contract = contract(
            operation("POST /carts", "createCart", 201, List.of(example("cree", Map.of(), Map.of("/id", "C1"))),
                  List.of(),
                  List.of(link("readCart", "path.cartId", "$response.header.Location"),
                        link("readItem", "query.cartId", "$response.body#/id"),
                        link("readItem", "itemId", "$request.body#/item"),
                        link("readOther", "cartId", "$response.body#/other"))),
            operation("GET /carts/{cartId}", "readCart", 200, List.of(example("lu", Map.of("cartId", "C1"), Map.of())),
                  List.of(), List.of()),
            operation("GET /items/{itemId}", "readItem", 200, List.of(example("item", Map.of(), Map.of())), List.of(),
                  List.of()),
            operation("GET /others/{cartId}", "readOther", 200, List.of(example("autre", Map.of(), Map.of())),
                  List.of(), List.of()));
      StepPatterns patterns = patterns(Map.of("crée", "POST /carts", "lit", "GET /carts/{cartId}", "article",
            "GET /items/{itemId}", "autre", "GET /others/{cartId}"));

      ScenarioWorkflow workflow = single(
            compose(List.of(scenario("Panier", "crée", "lit", "autre", "article")), patterns, contract));

      assertEquals(List.of("", "", "UnchainedParameter cartId", "UnchainedParameter itemId"), flags(workflow));
      assertEquals("$response.header.Location",
            grounded(workflow).get(1).wiring().inputs().inputs().getFirst().output().expression());
   }

   @Test
   void theSameOperationTwiceGetsItsOwnStepIdAndAnIdentifierArazzoCannotTakeIsReplaced() {
      WorkflowContract contract = contract(
            operation("GET /ping", "ping", 200, List.of(example("pong", Map.of(), Map.of())), List.of(), List.of()),
            operation("GET /pong", "pong me!", 200, List.of(example("ping", Map.of(), Map.of())), List.of(),
                  List.of()));

      ScenarioWorkflow workflow = single(compose(List.of(scenario("Ping", "ping", "ping", "pong")),
            patterns(Map.of("ping", "GET /ping", "pong", "GET /pong")), contract));

      assertEquals(List.of("ping", "ping-2", "step-3"),
            grounded(workflow).stream().map(step -> step.call().id().value()).toList());
      DocumentMapping document = WorkflowDocument.of(workflow, SOURCE).mapping();
      List<DocumentNode> steps = ((DocumentSequence) ((DocumentMapping) ((DocumentSequence) document.entries()
            .get("workflows")).elements().getFirst()).entries().get("steps")).elements();
      assertEquals(new DocumentText("ping"), ((DocumentMapping) steps.get(1)).entries().get("operationId"));
      assertEquals(new DocumentText("{$sourceDescriptions.order-api.url}#/paths/~1pong/get"),
            ((DocumentMapping) steps.get(2)).entries().get("operationPath"));
   }

   @Test
   void workflowIdsAreAsciiAndUniqueAndTheTitleFallsBackToTheIdWhenTheNameCannotBeWritten() {
      ComposedWorkflows composed = compose(
            List.of(scenario("Payer une commande", "ping"), scenario("Payer une commande", "ping"),
                  scenario("日本", "ping"), scenario("Jeton ghp_" + "a".repeat(36), "ping"),
                  scenario("x".repeat(121), "ping")),
            patterns(Map.of("ping", "GET /ping")), contract(operation("GET /ping", "ping", 200,
                  List.of(example("pong", Map.of(), Map.of())), List.of(), List.of())));

      assertEquals(
            List.of("payer-une-commande", "payer-une-commande-2", "workflow", "jeton-ghp-" + "a".repeat(36),
                  "x".repeat(64)),
            composed.workflows().stream().map(workflow -> workflow.heading().id().value()).toList());
      assertEquals(List.of("Payer une commande", "日本", "jeton-ghp-" + "a".repeat(36), "x".repeat(64)), composed
            .workflows().stream().skip(1).map(workflow -> title(WorkflowDocument.of(workflow, SOURCE))).toList());
   }

   @Test
   void hostileScenariosStepsAndPatternsAreBoundedAndCounted() {
      List<PatternMapping> mappings = new ArrayList<>();
      mappings.add(new PatternMapping(new StepPattern("{a}{b}{c}{d}{e}{f} fin"), new OperationKey("GET /ping")));
      mappings.add(
            new PatternMapping(new StepPattern("{p0} {p1} {p2} {p3} {p4} {p5} {p6}"), new OperationKey("GET /ping")));
      mappings.add(new PatternMapping(new StepPattern("x".repeat(201)), new OperationKey("GET /ping")));
      mappings.add(new PatternMapping(new StepPattern("ping"), new OperationKey("GET /ping")));
      IntStream.range(0, 200).forEach(index -> mappings
            .add(new PatternMapping(new StepPattern("motif " + index), new OperationKey("GET /ping"))));
      StepPatterns patterns = StepPatterns.of(mappings);
      List<Scenario> scenarios = new ArrayList<>();
      scenarios.add(scenario("Long", "ping " + "y".repeat(290)));
      scenarios.add(scenario("Trop long", "z".repeat(301)));
      scenarios.add(scenario("Trop de pas", Collections.nCopies(25, "ping").toArray(String[]::new)));
      IntStream.range(0, 100).forEach(index -> scenarios.add(scenario("S" + index, "ping")));

      ComposedWorkflows composed = compose(scenarios, patterns, contract(
            operation("GET /ping", "ping", 200, List.of(example("pong", Map.of(), Map.of())), List.of(), List.of())));

      assertEquals(WorkflowComposer.MOST_SCENARIOS, composed.workflows().size());
      assertEquals(List.of(new WorkflowOmission("scenario", 3), new WorkflowOmission("pattern", 6),
            new WorkflowOmission("match", 1)), composed.omissions().omissions());
      assertEquals(List.of("NoOperation "), flags(composed.workflows().get(0)));
      assertEquals(List.of("StepTooLong 300"), flags(composed.workflows().get(1)));
      List<String> tooMany = flags(composed.workflows().get(2));
      assertEquals(21, tooMany.size());
      assertEquals("TooManySteps 25", tooMany.getLast());
      assertFalse(composed.workflows().get(2).built());
      assertTrue(composed.workflows().get(3).built());
   }

   @Test
   void aCapturedValueThatNamesNoEnumeratedFieldIsCountedNotWritten() {
      StepPatterns patterns = patterns(Map.of("Claire crée une commande pour {client}", "POST /orders",
            "Claire relit la commande au statut {status} en {devise}", "GET /orders/{orderId}", "Claire consulte {x}",
            "GET /inconnue"));

      ComposedWorkflows composed = compose(
            List.of(scenario("Payer une commande", "Claire crée une commande pour <client>",
                  "Claire relit la commande au statut PAID en EUR", "Claire consulte tout")),
            patterns, orderApi());

      assertEquals(List.of(new WorkflowOmission("capture", 2)), composed.omissions().omissions());
      List<GroundedStep> steps = grounded(composed.workflows().getFirst());
      assertEquals(
            List.of(List.of("$statusCode == 201"), List.of("$statusCode == 200", "$response.body#/status == 'PAID'")),
            steps.stream().map(step -> step.wiring().criteria().conditions()).toList());
   }

   @Test
   void theDocumentWritesTheWorkflowWithItsSourceStepsCriteriaInputsAndOutputs() {
      ScenarioWorkflow workflow = single(compose(List
            .of(scenario("Payer une commande", "Claire crée une commande", "Claire relit la commande au statut PAID")),
            orderPatterns(), orderApi()));

      String flat = String.join("\n", FlatDocument.lines(WorkflowDocument.of(workflow, SOURCE).mapping())) + "\n";

      assertEquals("""
            arazzo: 1.1.0
            info > title: Payer une commande
            info > version: 1.0.0
            sourceDescriptions[0] > name: order-api
            sourceDescriptions[0] > url: ../order-api-1.3.yaml
            sourceDescriptions[0] > type: openapi
            workflows[0] > workflowId: payer-une-commande
            workflows[0] > x-foundry-scenario: features/order-flow.feature#payer-une-commande
            workflows[0] > steps[0] > stepId: createOrder
            workflows[0] > steps[0] > operationId: createOrder
            workflows[0] > steps[0] > x-foundry-example: commande-creee
            workflows[0] > steps[0] > successCriteria[0] > condition: $statusCode == 201
            workflows[0] > steps[0] > outputs > orderId: $response.body#/id
            workflows[0] > steps[1] > stepId: getOrder
            workflows[0] > steps[1] > operationId: getOrder
            workflows[0] > steps[1] > x-foundry-example: commande-payee
            workflows[0] > steps[1] > parameters[0] > name: orderId
            workflows[0] > steps[1] > parameters[0] > in: path
            workflows[0] > steps[1] > parameters[0] > value: $steps.createOrder.outputs.orderId
            workflows[0] > steps[1] > successCriteria[0] > condition: $statusCode == 200
            workflows[0] > steps[1] > successCriteria[1] > condition: $response.body#/status == 'PAID'
            """, flat);
   }

   @Test
   void theFlagsHaveTheirCodes() {
      assertEquals(
            List.of("NoOperation", "NoSuccessResponse", "CriterionOutsideContract", "UnchainedParameter", "NoExample",
                  "NoCoherentExample", "StepTooLong", "TooManySteps"),
            List.of(StepFlag.values()).stream().map(StepFlag::code).toList());
   }

   @Test
   void aStepTriesTheContractsLinksThenTheTeamsThenThoseDeducedFromTheLocationHeader() {
      WorkflowContract bare = contract(
            operation("POST /orders", "createOrder", 201,
                  List.of(example("commande-creee", Map.of(), Map.of("/id", "ORD-1", "/ref", "ORD-1"))), List.of(),
                  List.of()),
            operation("GET /orders/{orderId}", "getOrder", 200,
                  List.of(example("lue", Map.of("orderId", "ORD-1"), Map.of("/status", "PAID"))),
                  List.of(new EnumeratedField("status", List.of("PAID"))), List.of()));
      WorkflowContract linked = contract(operation("POST /orders", "createOrder", 201,
            List.of(example("commande-creee", Map.of(), Map.of("/id", "ORD-1", "/ref", "ORD-1"))), List.of(),
            List.of(link("getOrder", "orderId", "$response.body#/id"))), bare.operations().operations().get(1));
      ProducerLinks located = traced("$response.body#/ref", LinkSource.LOCATION);
      ProducerLinks both = traced("$response.body#/ref", LinkSource.LOCATION)
            .and(traced("$response.body#/id", LinkSource.DICTIONARY));
      List<Scenario> scenarios = List
            .of(scenario("Relire", "Claire crée une commande", "Claire relit la commande au statut PAID"));

      assertEquals("$response.body#/id contract",
            chained(composer.compose(scenarios, orderPatterns(), new LinkedContract(linked, both))));
      assertEquals("$response.body#/id dictionary",
            chained(composer.compose(scenarios, orderPatterns(), new LinkedContract(bare, both))));
      ComposedWorkflows deduced = composer.compose(scenarios, orderPatterns(), new LinkedContract(bare, located));
      assertEquals("$response.body#/ref location", chained(deduced));
      assertEquals(List.of(new StepChain(new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}"))),
            single(deduced).steps().chains(LinkSource.LOCATION));
      assertEquals(List.of(), single(deduced).steps().chains(LinkSource.DICTIONARY));
      assertEquals(LinkSource.LOCATION, single(deduced).steps().outputs(new StepId("createOrder")).getFirst().origin());
      assertEquals("$response.body#/id contract", chained(composer.compose(scenarios, orderPatterns(), linked)));
      ProducerLinks elsewhere = new ProducerLinks(List.of(new ProducerLink(new OperationKey("POST /payments"),
            new TracedLink(link("getOrder", "orderId", "$response.body#/id"), LinkSource.DICTIONARY)))).and(located);
      assertEquals("$response.body#/ref location",
            chained(composer.compose(scenarios, orderPatterns(), new LinkedContract(bare, elsewhere))));
   }

   @Test
   void onlyTheDeducedLinksABuiltWorkflowChainsThroughTheLocationAreProposed() {
      WorkflowContract bare = contract(
            operation("POST /orders", "createOrder", 201,
                  List.of(example("commande-creee", Map.of(), Map.of("/id", "ORD-1"))), List.of(), List.of()),
            operation("GET /orders/{orderId}", "getOrder", 200,
                  List.of(example("lue", Map.of("orderId", "ORD-1"), Map.of("/status", "PAID"))),
                  List.of(new EnumeratedField("status", List.of("PAID"))), List.of()),
            operation("GET /carts/{cartId}", "getCart", 200, List.of(), List.of(), List.of()));
      DeducedLink order = deduced("GET /orders/{orderId}");
      DeducedLinks deduced = new DeducedLinks(List.of(order, deduced("GET /carts/{cartId}")));
      List<Scenario> scenarios = List
            .of(scenario("Relire", "Claire crée une commande", "Claire relit la commande au statut PAID"));

      ComposedWorkflows composed = composer.compose(scenarios, orderPatterns(),
            new LinkedContract(bare, deduced.asProducerLinks()));
      ComposedWorkflows declared = composer.compose(scenarios, orderPatterns(),
            new LinkedContract(bare, new ProducerLinks(List.of(new ProducerLink(order.link().operation(),
                  new TracedLink(order.link().link().link(), LinkSource.DICTIONARY))))));
      ComposedWorkflows unbuilt = composer.compose(List.of(
            scenario("Relire", "Claire crée une commande", "Claire relit la commande au statut PAID", "Claire danse")),
            orderPatterns(), new LinkedContract(bare, deduced.asProducerLinks()));

      assertEquals(List.of(order), deduced.chainedIn(composed.workflows()));
      assertEquals(List.of(), deduced.chainedIn(declared.workflows()));
      assertEquals(List.of(), deduced.chainedIn(unbuilt.workflows()));
      assertEquals(List.of(),
            new DeducedLinks(List.of(new DeducedLink(new ProducerLink(order.link().operation(),
                  new TracedLink(new ContractLink(new LinkTarget(Optional.of("getOrder"), Optional.empty()),
                        List.of(new LinkParameter("orderId", "$response.body#/id"))), LinkSource.LOCATION)),
                  1))).chainedIn(composed.workflows()));
   }

   private static DeducedLink deduced(String target) {
      return new DeducedLink(new ProducerLink(new OperationKey("POST /orders"),
            new TracedLink(
                  new ContractLink(new LinkTarget(Optional.empty(), Optional.of(new OperationKey(target))),
                        List.of(
                              new LinkParameter(target.contains("cart") ? "cartId" : "orderId", "$response.body#/id"))),
                  LinkSource.LOCATION)),
            3);
   }

   private static ProducerLinks traced(String expression, LinkSource origin) {
      return new ProducerLinks(List.of(new ProducerLink(new OperationKey("POST /orders"),
            new TracedLink(new ContractLink(
                  new LinkTarget(Optional.empty(), Optional.of(new OperationKey("GET /orders/{orderId}"))),
                  List.of(new LinkParameter("orderId", expression))), origin))));
   }

   private static String chained(ComposedWorkflows composed) {
      ChainedInput input = grounded(single(composed)).get(1).wiring().inputs().inputs().getFirst();
      return input.output().expression() + " " + input.output().origin().code();
   }

   private ComposedWorkflows compose(List<Scenario> scenarios, StepPatterns patterns, WorkflowContract contract) {
      return composer.compose(scenarios, patterns, contract);
   }

   private static ScenarioWorkflow single(ComposedWorkflows composed) {
      assertEquals(1, composed.workflows().size());
      return composed.workflows().getFirst();
   }

   private static List<GroundedStep> grounded(ScenarioWorkflow workflow) {
      return workflow.steps().steps().stream().map(ComposedStep::verdict).filter(GroundedStep.class::isInstance)
            .map(GroundedStep.class::cast).toList();
   }

   private static List<String> flags(ScenarioWorkflow workflow) {
      return workflow.steps().steps().stream().map(ComposedStep::verdict).map(
            verdict -> verdict instanceof FlaggedStep flagged ? flagged.flag().code() + " " + flagged.detail() : "")
            .toList();
   }

   private static String title(WorkflowDocument document) {
      return ((DocumentText) ((DocumentMapping) document.mapping().entries().get("info")).entries().get("title"))
            .value();
   }

   private static Scenario scenario(String name, String... steps) {
      return Scenario.of(FEATURE, name, List.of(), List.of(steps), new ScenarioRows(List.of()));
   }

   private static StepPatterns orderPatterns() {
      return patterns(Map.of("Claire crée une commande", "POST /orders", "Claire paie la commande",
            "POST /orders/{orderId}/payments", "Claire relit la commande au statut {status}", "GET /orders/{orderId}"));
   }

   private static StepPatterns patterns(Map<String, String> patterns) {
      return StepPatterns.of(patterns.entrySet().stream()
            .map(entry -> new PatternMapping(new StepPattern(entry.getKey()), new OperationKey(entry.getValue())))
            .toList());
   }

   private static WorkflowContract orderApi() {
      return contract(
            operation("POST /orders", "createOrder", 201,
                  List.of(example("commande-creee", Map.of(), Map.of("/id", "ORD-104233", "/status", "CREATED"))),
                  List.of(),
                  List.of(link("payOrder", "orderId", "$response.body#/id"),
                        link("getOrder", "orderId", "$response.body#/id"))),
            operation("POST /orders/{orderId}/payments", "payOrder", 201,
                  List.of(example("paiement-refuse", Map.of("orderId", "ORD-000001"), Map.of("/id", "PAY-1")),
                        example("paiement-accepte", Map.of("orderId", "ORD-104233"), Map.of("/id", "PAY-5531"))),
                  List.of(), List.of()),
            operation("GET /orders/{orderId}", "getOrder", 200,
                  List.of(
                        example("password=hunter2-hunter2", Map.of("orderId", "ORD-104233"), Map.of("/status", "PAID")),
                        example("commande-en-attente", Map.of("orderId", "ORD-104233"), Map.of("/status", "CREATED")),
                        example("autre-commande", Map.of("orderId", "ORD-999999"), Map.of("/status", "PAID")),
                        example("commande-payee", Map.of("orderId", "ORD-104233"), Map.of("/status", "PAID"))),
                  List.of(new EnumeratedField("status", List.of("CREATED", "PAID", "CANCELLED"))), List.of()));
   }

   private static WorkflowContract contract(WorkflowOperation... operations) {
      return new WorkflowContract(SOURCE, new WorkflowOperations(List.of(operations)));
   }

   private static WorkflowOperation operation(String key, String identifier, int status, List<NamedExample> examples,
         List<EnumeratedField> fields, List<ContractLink> links) {
      List<DeclaredParameter> parameters = Pattern.compile("\\{([^}]+)}").matcher(key).results()
            .map(match -> new DeclaredParameter(match.group(1), ParameterPlace.PATH)).toList();
      return new WorkflowOperation(new OperationKey(key),
            new OperationFacts(new OperationAddress(Optional.of(identifier), new DeclaredParameters(parameters)),
                  new OperationBehaviour(
                        new OperationAnswer(Optional.of(new SuccessStatus(status)).filter(success -> status > 0),
                              new AnswerTerms(new EnumeratedFields(fields), new ContractLinks(links))),
                        new NamedExamples(examples))));
   }

   private static NamedExample example(String name, Map<String, String> parameters, Map<String, String> body) {
      return new NamedExample(name, new ExampleScalars(sorted(parameters), sorted(body)));
   }

   private static SequencedMap<String, String> sorted(Map<String, String> values) {
      return values.entrySet().stream().sorted(Map.Entry.comparingByKey()).collect(
            Collectors.toMap(Map.Entry::getKey, Map.Entry::getValue, (first, second) -> first, LinkedHashMap::new));
   }

   private static ContractLink link(String target, String parameter, String expression) {
      return new ContractLink(new LinkTarget(Optional.of(target), Optional.empty()),
            List.of(new LinkParameter(parameter, expression)));
   }
}
