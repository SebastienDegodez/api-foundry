package io.github.qa.foundry.domain.design;

import static io.github.qa.foundry.domain.design.LifecycleContracts.contract;
import static io.github.qa.foundry.domain.design.LifecycleContracts.example;
import static io.github.qa.foundry.domain.design.LifecycleContracts.operation;
import static io.github.qa.foundry.domain.design.Schemas.enumerated;
import static io.github.qa.foundry.domain.design.Schemas.object;
import static io.github.qa.foundry.domain.design.Schemas.patterned;
import static io.github.qa.foundry.domain.design.Schemas.scalar;
import static io.github.qa.foundry.domain.design.Schemas.withExample;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The examples of the steps of an existing Arazzo (E3.8, E3.4): each step on
 * the operation it names, the identifier of an earlier step's example
 * propagated to its parameter, an accepted example reused, else one designed,
 * and the steps no example can be given flagged.
 */
class ArazzoExampleDesignerTest {
   private static final MediaType JSON = new MediaType("application/json");
   private static final ValueResolution RESOLUTION = ValueResolution.of(new Seed("4211"), ExamplesMode.COMPLETE,
         ValueLanguage.FR, new SeededDrawSource());
   private static final EnumeratedField STATUS = new EnumeratedField("status", List.of("CREATED", "PAID"));
   private static final String CREATE_ORDER = "POST /orders";
   private static final String GET_ORDER = "GET /orders/{orderId}";
   private static final String FROM_CREATE = "$steps.create.outputs.orderId";
   private static final String PAID = "$response.body#/status == 'PAID'";
   private static final WrittenSource ORDER_API = new WrittenSource("order-api", "../order-api-2.0.yaml");

   private final ArazzoExampleDesigner designer = new ArazzoExampleDesigner();

   @Test
   void theIdentifierTheCreationAnswersIsTheOneTheReadTakesInItsNewExample() {
      CompletedWorkflows completed = complete(orders(), createThenRead(PAID));

      GivenExample create = given(completed, 0);
      assertEquals(List.of("creee", ExampleReuse.REUSED),
            List.of(create.chosen().example().name(), create.provenance().reuse()));
      GivenExample read = given(completed, 1);
      assertEquals(List.of(new PropagatedValue("orderId", new PropagatedSource(FROM_CREATE, "ORD-1"))),
            read.provenance().values());
      assertEquals(ExampleReuse.DESIGNED, read.provenance().reuse());
      assertEquals("arazzo place read", read.chosen().example().name());
      Example designed = completed.designed().stream().findFirst().orElseThrow();
      assertEquals(Technique.ARAZZO, designed.technique());
      assertEquals(new OperationKey(GET_ORDER), designed.operation());
      assertEquals(Map.of("orderId", "ORD-1"), read.chosen().example().scalars().parameters());
      assertEquals("PAID", read.chosen().example().scalars().body().get("/status"));
      assertEquals("ORD-1", read.chosen().example().scalars().body().get("/id"));
      Example propagated = completed.designed().stream().findFirst().orElseThrow();
      assertEquals(List.of("arazzo " + FROM_CREATE, "arazzo " + FROM_CREATE),
            List.of(origin(propagated, "request.parameters.orderId"), origin(propagated, "response.body.id")));
      assertEquals(List.of("arazzo " + FROM_CREATE, "arazzo " + PAID), designed.values().values().stream()
            .map(trace -> trace.origin().source()).filter(source -> source.startsWith("arazzo")).distinct().toList());
   }

   @Test
   void anAcceptedExampleThatHoldsTheIdentifierAndTheCriteriaIsReusedNotDesigned() {
      WorkflowContract contract = contract(creation(),
            operation(GET_ORDER, "getOrder", List.of(STATUS),
                  List.of(example("autre", Map.of("orderId", "ORD-9"), Map.of("/id", "ORD-9", "/status", "PAID")),
                        example("payee", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "PAID")))));

      CompletedWorkflows completed = complete(contract, createThenRead(PAID));

      assertEquals(List.of("payee", ExampleReuse.REUSED),
            List.of(given(completed, 1).chosen().example().name(), given(completed, 1).provenance().reuse()));
      assertEquals(List.of(), completed.designed().stream().toList());
   }

   @Test
   void anAcceptedExampleOfTheSameIdentifierAtAnotherStateFlagsTheStep() {
      WorkflowContract contract = contract(creation(), operation(GET_ORDER, "getOrder", List.of(STATUS),
            List.of(example("lue", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "CREATED")))));

      assertEquals(new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, GET_ORDER),
            outcome(complete(contract, createThenRead(PAID)), 1));
   }

   @Test
   void aStepNamesItsOperationByIdentifierQualifiedIdentifierOrPath() {
      WrittenWorkflow workflow = workflow("place", step("create", "$sourceDescriptions.order-api.createOrder"),
            new WrittenStep("read",
                  new WrittenCall(
                        new WrittenOperation(Optional.empty(),
                              Optional.of("{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get")),
                        exchange(Map.of("orderId", FROM_CREATE), Map.of(), List.of()))));

      CompletedWorkflows completed = complete(orders(), workflow);

      assertEquals(new OperationKey(CREATE_ORDER), given(completed, 0).chosen().operation().key());
      assertEquals(new OperationKey(GET_ORDER), given(completed, 1).chosen().operation().key());
   }

   @Test
   void aStepOnAnOperationTheContractDoesNotHoldIsFlaggedAndTheOthersAreCompleted() {
      WrittenWorkflow workflow = workflow("cancel", step("create", "createOrder"),
            new WrittenStep("cancel", call("cancelOrder", Map.of("orderId", FROM_CREATE))),
            new WrittenStep("sub",
                  new WrittenCall(new WrittenOperation(Optional.empty(), Optional.empty()),
                        exchange(Map.of(), Map.of(), List.of()))),
            new WrittenStep("odd", call("cancel order!", Map.of())),
            new WrittenStep("read", call("getOrder", Map.of("orderId", "$steps.cancel.outputs.orderId"))));

      CompletedWorkflows completed = complete(orders(), workflow);

      assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, "cancelOrder"), outcome(completed, 1));
      assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, ""), outcome(completed, 2));
      assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, ""), outcome(completed, 3));
      assertEquals(List.of(), given(completed, 4).provenance().values());
   }

   @Test
   void anOperationPathThatIsTheJsonPointerAloneNamesItsOperation() {
      assertEquals(new OperationKey(CREATE_ORDER),
            given(complete(orders(),
                  workflow("w",
                        new WrittenStep("s",
                              new WrittenCall(
                                    new WrittenOperation(Optional.empty(), Optional.of("#/paths/~1orders/post")),
                                    exchange(Map.of(), Map.of(), List.of()))))),
                  0).chosen().operation().key());
   }

   @Test
   void anOperationPathThatNamesNoOperationOfTheContractIsFlagged() {
      List.of("{$sourceDescriptions.order-api.url}#/paths/~1orders/fetch", "https://other.example.com/api.yaml",
            "#/paths/orders/post", "#/paths/~1orders~0archive/get", "x", "")
            .forEach(path -> assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, ""), outcome(complete(orders(),
                  workflow("w",
                        new WrittenStep("s", new WrittenCall(new WrittenOperation(Optional.empty(), Optional.of(path)),
                              exchange(Map.of(), Map.of(), List.of()))))),
                  0), path));
   }

   @Test
   void anOperationWithoutSuccessResponseOrACriterionOutsideTheEnumerationIsFlagged() {
      WorkflowOperation failing = new WorkflowOperation(new OperationKey("DELETE /orders"),
            new OperationFacts(new OperationAddress(Optional.of("purge"), new DeclaredParameters(List.of())),
                  new OperationBehaviour(
                        new OperationAnswer(Optional.empty(),
                              new AnswerTerms(new EnumeratedFields(List.of()), new ContractLinks(List.of()))),
                        new NamedExamples(List.of()))));
      WorkflowContract contract = contract(creation(), failing, read(List.of()));

      CompletedWorkflows completed = complete(contract, workflow("w", step("purge", "purge"),
            step("create", "createOrder"),
            new WrittenStep("read", new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
                  exchange(Map.of("orderId", FROM_CREATE), Map.of(), List.of("$response.body#/status == 'LOST'"))))));

      assertEquals(new FlaggedStep(StepFlag.NO_SUCCESS_RESPONSE, "DELETE /orders"), outcome(completed, 0));
      assertEquals(new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, "status"), outcome(completed, 2));
   }

   @Test
   void onlyAStepOutputOfABodyTheEarlierExampleHoldsIsPropagated() {
      SequencedMap<String, String> outputs = new LinkedHashMap<>();
      outputs.put("orderId", "$response.body#/id");
      outputs.put("location", "$response.header.Location");
      outputs.put("missing", "$response.body#/none");
      WrittenWorkflow workflow = workflow("w",
            new WrittenStep("create",
                  new WrittenCall(new WrittenOperation(Optional.of("createOrder"), Optional.empty()),
                        new WrittenExchange(new LinkedHashMap<>(), new WrittenResults(outputs, List.of())))),
            new WrittenStep("read", call("getOrder", Map.of("orderId", "$steps.create.outputs.location"))),
            new WrittenStep("again", call("getOrder", Map.of("orderId", "$steps.create.outputs.missing"))),
            new WrittenStep("literal", call("getOrder", Map.of("orderId", "ORD-7"))),
            new WrittenStep("input", call("getOrder", Map.of("orderId", "$inputs.orderId"))),
            new WrittenStep("unknown", call("getOrder", Map.of("orderId", "$steps.nobody.outputs.orderId"))),
            new WrittenStep("chained", call("getOrder", Map.of("orderId", " " + FROM_CREATE + " "))));

      CompletedWorkflows completed = complete(orders(), workflow);

      List.of(1, 2, 4, 5)
            .forEach(index -> assertEquals(List.of(), given(completed, index).provenance().values(), "step " + index));
      assertEquals(List.of(new PropagatedValue("orderId", new PropagatedSource("ORD-7", "ORD-7"))),
            given(completed, 3).provenance().values());
      assertEquals(Map.of("orderId", "ORD-7"), given(completed, 3).chosen().example().scalars().parameters());
      assertEquals(List.of(new PropagatedValue("orderId", new PropagatedSource(FROM_CREATE, "ORD-1"))),
            given(completed, 6).provenance().values());
   }

   @Test
   void theSameOperationAndValuesGiveOneExampleAndANameTakenIsSuffixed() {
      WorkflowContract contract = contract(creation(), read(List.of(
            example("arazzo place read", Map.of("orderId", "ORD-0"), Map.of("/id", "ORD-0", "/status", "CREATED")))));
      WrittenWorkflow place = workflow("place", step("create", "createOrder"), new WrittenStep("read", read(PAID)),
            new WrittenStep("reread", read(PAID)));

      CompletedWorkflows completed = complete(contract, place,
            workflow("place", step("create", "createOrder"), new WrittenStep("read", read(PAID))));

      assertEquals(List.of("arazzo place read-2"), completed.designed().stream().map(Example::name).toList());
      assertEquals("arazzo place read-2", given(completed, 2).chosen().example().name());
      assertEquals(ExampleReuse.DESIGNED, given(completed, 2).provenance().reuse());
      assertEquals("arazzo place read-2",
            ((GivenExample) completed.workflows().get(1).steps().get(1).outcome()).chosen().example().name());
   }

   @Test
   void noExampleWhenTheRestContractLacksTheOperationOrTheDesignCannotHoldTheCriterion() {
      WorkflowContract contract = contract(creation(), read(List.of()),
            operation("GET /archives", "getArchive", List.of(), List.of()));

      CompletedWorkflows completed = complete(contract, workflow("w", step("create", "createOrder"),
            step("archive", "getArchive"),
            new WrittenStep("read", new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
                  exchange(Map.of(), Map.of(), List.of("$response.body#/label == 'gift'", "$statusCode == 200"))))));

      assertEquals(new FlaggedStep(StepFlag.NO_EXAMPLE, "GET /archives"), outcome(completed, 1));
      assertEquals(new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, GET_ORDER), outcome(completed, 2));
   }

   @Test
   void atMostTwentyWorkflowsOfTwentyStepsAreRead() {
      List<WrittenStep> steps = IntStream.rangeClosed(1, 22).mapToObj(index -> step("s" + index, "createOrder"))
            .toList();
      List<WrittenWorkflow> workflows = new ArrayList<>();
      workflows.add(new WrittenWorkflow("long", steps));
      IntStream.range(0, 20).forEach(index -> workflows.add(workflow("w" + index, step("create", "createOrder"))));

      CompletedWorkflows completed = designer.complete(new WrittenWorkflows(workflows),
            new ArazzoContract(orders(), rest()), RESOLUTION);

      assertEquals(ArazzoExampleDesigner.MOST_WORKFLOWS, completed.workflows().size());
      List<CompletedStep> read = completed.workflows().getFirst().steps();
      assertEquals(21, read.size());
      assertEquals(new StepHeading(1, "s1"), read.getFirst().heading());
      assertEquals(20, complete(orders(), new WrittenWorkflow("twenty", steps.subList(0, 20))).workflows().getFirst()
            .steps().size());
      assertEquals(new CompletedStep(new StepHeading(21, "s21"), new FlaggedStep(StepFlag.TOO_MANY_STEPS, "22")),
            read.getLast());
   }

   @Test
   void aLiteralIdentifierIsTakenAsWrittenAndAnAcceptedExampleOfItAtAnotherStateFlagsTheStep() {
      WorkflowContract contract = contract(creation(),
            read(List.of(example("lue", Map.of("orderId", "ORD-0"), Map.of("/id", "ORD-0", "/status", "CREATED")))));

      CompletedWorkflows completed = complete(contract, workflow("w", new WrittenStep("seven", literalRead("ORD-7")),
            new WrittenStep("zero", literalRead("ORD-0"))));

      GivenExample seven = given(completed, 0);
      assertEquals(List.of(ExampleReuse.DESIGNED, Map.of("orderId", "ORD-7")),
            List.of(seven.provenance().reuse(), seven.chosen().example().scalars().parameters()));
      assertEquals(new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, GET_ORDER), outcome(completed, 1));
      Example designed = completed.designed().stream().findFirst().orElseThrow();
      assertEquals(List.of("arazzo ORD-7", "arazzo ORD-7", "arazzo " + PAID),
            List.of(origin(designed, "request.parameters.orderId"), origin(designed, "response.body.id"),
                  origin(designed, "response.body.status")));
   }

   @Test
   void aNewExampleDrawsAPathValueNoAcceptedExampleTakesAndItsBodyIdAnswersIt() {
      WorkflowContract contract = contract(creation(),
            read(List.of(example("lue", Map.of("orderId", "ORD-0"), Map.of("/id", "ORD-0", "/status", "CREATED")))));

      CompletedWorkflows completed = complete(contract,
            workflow("w",
                  new WrittenStep("input",
                        new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
                              exchange(Map.of("orderId", "$inputs.orderId"), Map.of(), List.of(PAID))))));

      Example drawn = completed.designed().stream().findFirst().orElseThrow();
      assertEquals(List.of("dispatch key", "dispatch key", "arazzo " + PAID),
            List.of(origin(drawn, "request.parameters.orderId"), origin(drawn, "response.body.id"),
                  origin(drawn, "response.body.status")));
      NamedExample designed = given(completed, 0).chosen().example();
      assertEquals(Map.of("orderId", "ORD-0-2"), designed.scalars().parameters());
      CompletedWorkflows twice = complete(contract,
            workflow("w", new WrittenStep("paid", inputRead(PAID)),
                  new WrittenStep("refused", inputRead("$response.body#/total == 'abc'")),
                  new WrittenStep("total", inputRead("$response.body#/total == '42.5'"))));
      assertEquals(List.of(Map.of("orderId", "ORD-0-2"), Map.of("orderId", "ORD-0-3")),
            List.of(given(twice, 0).chosen().example().scalars().parameters(),
                  given(twice, 2).chosen().example().scalars().parameters()));
      assertEquals(List.of("ORD-0-2", "PAID"),
            List.of(designed.scalars().body().get("/id"), designed.scalars().body().get("/status")));
   }

   @Test
   void aPathParameterThatAdmitsNoOtherValueFlagsTheStepRatherThanTakeAnotherExamplesPath() {
      List.of(patterned("^ORD-[0-9]{6}$", "\"ORD-000000\""), enumerated("string", "\"ORD-000000\""))
            .forEach(orderId -> {
               WorkflowContract accepted = contract(creation(), read(List.of(example("lue",
                     Map.of("orderId", "ORD-000000"), Map.of("/id", "ORD-000000", "/status", "CREATED")))));
               CompletedWorkflows paid = designer
                     .complete(new WrittenWorkflows(List.of(workflow("w", new WrittenStep("paid", inputRead(PAID)))),
                           List.of(ORDER_API)), new ArazzoContract(accepted, rest(orderId)), RESOLUTION);
               assertEquals(new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, GET_ORDER), outcome(paid, 0));

               CompletedWorkflows twice = designer.complete(new WrittenWorkflows(
                     List.of(workflow("w", new WrittenStep("paid", inputRead(PAID)),
                           new WrittenStep("total", inputRead("$response.body#/total == '42.5'")))),
                     List.of(ORDER_API)), new ArazzoContract(orders(), rest(orderId)), RESOLUTION);
               assertEquals(Map.of("orderId", "ORD-000000"), given(twice, 0).chosen().example().scalars().parameters());
               assertEquals(new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, GET_ORDER), outcome(twice, 1));
            });
   }

   @Test
   void aPathParameterThatEnumeratesAnotherValueTakesItRatherThanFlagTheStep() {
      WorkflowContract accepted = contract(creation(), read(List
            .of(example("lue", Map.of("orderId", "ORD-000000"), Map.of("/id", "ORD-000000", "/status", "CREATED")))));

      CompletedWorkflows paid = designer
            .complete(
                  new WrittenWorkflows(List.of(workflow("w", new WrittenStep("paid", inputRead(PAID)))),
                        List.of(ORDER_API)),
                  new ArazzoContract(accepted,
                        rest(new SchemaSpec(
                              new DeclaredValues(Optional.empty(),
                                    new EnumeratedValues(List.of(new ExampleValue("\"ORD-000000\""),
                                          new ExampleValue("\"ORD-000001\"")))),
                              new SchemaStructure(new SchemaType("string", null), SchemaMembers.none())))),
                  RESOLUTION);

      assertEquals(Map.of("orderId", "ORD-000001"), given(paid, 0).chosen().example().scalars().parameters());
   }

   @Test
   void aPathValueIsHeldAsTextNotAsANumber() {
      WorkflowContract contract = contract(creation(),
            read(List.of(example("lue", Map.of("orderId", "7"), Map.of("/id", "7", "/status", "PAID")))));

      CompletedWorkflows completed = complete(contract, workflow("w", new WrittenStep("read", literalRead("007"))));

      assertEquals(Map.of("orderId", "007"), given(completed, 0).chosen().example().scalars().parameters());
      assertEquals(ExampleReuse.DESIGNED, given(completed, 0).provenance().reuse());
   }

   @Test
   void theContractStandsForTheSourceDescriptionWhoseStepsItResolvesMost() {
      WrittenWorkflow workflow = workflow("w", step("create", "$sourceDescriptions.orders.createOrder"),
            step("read", "$sourceDescriptions.orders.getOrder"),
            step("pay", "$sourceDescriptions.payments.createOrder"),
            new WrittenStep("path",
                  new WrittenCall(
                        new WrittenOperation(Optional.empty(),
                              Optional.of("{$sourceDescriptions.payments.url}#/paths/~1refunds/post")),
                        exchange(Map.of(), Map.of(), List.of()))));

      CompletedWorkflows completed = designer
            .complete(
                  new WrittenWorkflows(List.of(workflow),
                        List.of(new WrittenSource("payments", "../payments.yaml"),
                              new WrittenSource("orders", "../o.yaml"))),
                  new ArazzoContract(orders(), rest()), RESOLUTION);

      assertEquals(new OperationKey(CREATE_ORDER), given(completed, 0).chosen().operation().key());
      assertEquals(new OperationKey(GET_ORDER), given(completed, 1).chosen().operation().key());
      assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, "payments.createOrder"), outcome(completed, 2));
      assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, "payments"), outcome(completed, 3));
   }

   @Test
   void onEqualStepsTheSourceWhoseUrlNamesTheContractFileWins() {
      List<WrittenSource> sources = List.of(new WrittenSource("other", "https://example.com/other.yaml"),
            new WrittenSource("orders", "https://example.com/api/order-api-2.0.yaml?raw=1"));
      WrittenWorkflow workflow = workflow("w", step("a", "$sourceDescriptions.other.createOrder"),
            step("b", "$sourceDescriptions.orders.createOrder"));

      CompletedWorkflows completed = designer.complete(new WrittenWorkflows(List.of(workflow), sources),
            new ArazzoContract(orders(), rest()), RESOLUTION);

      assertEquals(new FlaggedStep(StepFlag.NO_OPERATION, "other.createOrder"), outcome(completed, 0));
      assertInstanceOf(GivenExample.class, outcome(completed, 1));
      assertEquals(Optional.empty(), ArazzoSources.contractOf(new WrittenWorkflows(List.of(),
            List.of(new WrittenSource("x", "a.yaml"), new WrittenSource("y", "b.yaml"))), orders()));
      assertEquals(Optional.of("orders"),
            ArazzoSources.contractOf(new WrittenWorkflows(List.of(), sources.subList(1, 2)), orders()));
   }

   @Test
   void aNumericCriterionIsHeldByTheSameNumberHoweverWritten() {
      WorkflowContract contract = contract(creation(), read(List.of(
            example("autre", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "PAID", "/total", "43")),
            example("lue", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "PAID", "/total", "42.5")))));

      CompletedWorkflows completed = complete(contract, workflow("w", step("create", "createOrder"),
            new WrittenStep("read", read("$response.body#/total == '42.50'"))));

      assertEquals(List.of("lue", ExampleReuse.REUSED),
            List.of(given(completed, 1).chosen().example().name(), given(completed, 1).provenance().reuse()));
   }

   @Test
   void onlyAParameterNamedAsAnIdentifierEndsThePathOfTheResource() {
      assertEquals(
            List.of(Optional.of("orderId"), Optional.of("order_id"), Optional.of("order-id"), Optional.empty(),
                  Optional.empty(), Optional.empty()),
            List.of("GET /orders/{orderId}", "GET /orders/{order_id}", "GET /orders/{order-id}", "GET /orders/{paid}",
                  "GET /grid/{grid}", "POST /orders/{orderId}/payments").stream()
                  .map(key -> PropagatedValues.identifierOf(new OperationKey(key))).toList());
   }

   @Test
   void aCriterionTheSchemaRefusesOrAnotherStatusCodeFlagsTheStep() {
      CompletedWorkflows completed = complete(orders(),
            workflow("w", step("create", "createOrder"),
                  new WrittenStep("typed", read("$response.body#/total == 'abc'")),
                  new WrittenStep("created",
                        new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
                              exchange(Map.of("orderId", FROM_CREATE), Map.of(), List.of("$statusCode == 201")))),
                  new WrittenStep("number", read("$response.body#/total == '42.5'"))));

      assertEquals(new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, "total"), outcome(completed, 1));
      assertEquals(new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, "$statusCode"), outcome(completed, 2));
      assertEquals("42.5", given(completed, 3).chosen().example().scalars().body().get("/total"));
   }

   @Test
   void aPropagatedValueTheFieldsSchemaRefusesIsNotWritten() {
      PropagatedValues values = new StepRequirements(
            List.of(new PropagatedValue("page", new PropagatedSource(FROM_CREATE, "ORD-1"))), List.of()).source();

      assertEquals(Optional.empty(), values.valueOf(new ValueField(new OperationKey("GET /orders"),
            ValuePath.parameter("page"), "page", scalar("integer"), Optional.empty())));
      assertEquals(Optional.of(new ExampleValue("3")),
            new StepRequirements(List.of(new PropagatedValue("page", new PropagatedSource("3", "3"))), List.of())
                  .source().valueOf(new ValueField(new OperationKey("GET /orders"), ValuePath.parameter("page"), "page",
                        scalar("integer"), Optional.empty()))
                  .map(ResolvedValue::value));
   }

   @Test
   void aDrawnIdentifierGoesToTheIdOnlyAsItsSchemaAcceptsIt() {
      ValueOrigin key = new ValueOrigin(ValueRank.TECHNIQUE, "dispatch key");
      ValuePath id = ValuePath.responseBody().property("id");
      DrawnIdentifier text = new DrawnIdentifier("orderId", new ResolvedValue(ExampleValue.ofText("ORD-0"), key));
      DrawnIdentifier number = new DrawnIdentifier("orderId", new ResolvedValue(new ExampleValue("7"), key));

      assertEquals(Optional.empty(),
            text.valueOf(new ValueField(new OperationKey(GET_ORDER), id, "id", scalar("integer"), Optional.empty())));
      assertEquals(Optional.of(new ResolvedValue(ExampleValue.ofText("7"), key)),
            number.valueOf(new ValueField(new OperationKey(GET_ORDER), id, "id", scalar("string"), Optional.empty())));
      assertEquals(Optional.of(new ResolvedValue(new ExampleValue("7"), key)),
            number.valueOf(new ValueField(new OperationKey(GET_ORDER), id, "id", scalar("integer"), Optional.empty())));
      assertEquals(Optional.of(new ResolvedValue(ExampleValue.ofText("ORD-0"), key)),
            text.valueOf(new ValueField(new OperationKey(GET_ORDER), ValuePath.parameter("orderId"), "orderId",
                  scalar("integer"), Optional.empty())));
      assertEquals(Optional.empty(), text.valueOf(new ValueField(new OperationKey(GET_ORDER), id, "id",
            object("id", scalar("string"), "status", scalar("string"), "total", scalar("number")), Optional.empty())));
      assertEquals(Optional.empty(), text.valueOf(new ValueField(new OperationKey(GET_ORDER),
            ValuePath.responseBody().property("status"), "status", scalar("string"), Optional.empty())));
   }

   @Test
   void aCriterionOnTheIdNamesTheResourceTheRequestTakes() {
      WorkflowContract contract = contract(creation(),
            read(List.of(example("lue", Map.of("orderId", "ORD-0"), Map.of("/id", "ORD-0", "/status", "CREATED")))));

      CompletedWorkflows completed = complete(contract,
            workflow("w", new WrittenStep("nine", inputRead("$response.body#/id == 'ORD-9'"))));

      NamedExample designed = given(completed, 0).chosen().example();
      assertEquals(List.of(Map.of("orderId", "ORD-9"), "ORD-9"),
            List.of(designed.scalars().parameters(), designed.scalars().body().get("/id")));
      Example nine = completed.designed().stream().findFirst().orElseThrow();
      assertEquals(List.of("arazzo $response.body#/id == 'ORD-9'", "arazzo $response.body#/id == 'ORD-9'"),
            List.of(origin(nine, "request.parameters.orderId"), origin(nine, "response.body.id")));
   }

   @Test
   void theIdOfTheResourceTheRequestNamesTakesItsIdentifierNotOfAnotherResource() {
      PropagatedValues values = new StepRequirements(
            List.of(new PropagatedValue("customerId", new PropagatedSource("CUS-1", "CUS-1")),
                  new PropagatedValue("orderId", new PropagatedSource(FROM_CREATE, "ORD-1"))),
            List.of()).source();
      ValuePath id = ValuePath.responseBody().property("id");

      assertEquals(Optional.of(ExampleValue.ofText("ORD-1")),
            values.valueOf(new ValueField(new OperationKey(GET_ORDER), id, "id", scalar("string"), Optional.empty()))
                  .map(ResolvedValue::value));
      assertEquals(Optional.empty(), values.valueOf(new ValueField(new OperationKey("POST /orders/{orderId}/payments"),
            id, "id", scalar("string"), Optional.empty())));
   }

   @Test
   void theTechniqueOfAnExistingWorkflowIsSelectedByNoCode() {
      assertThrows(TechniqueNotSupported.class, () -> Technique.withText("arazzo"));
      assertThrows(TechniqueNotSupported.class, () -> AlgorithmCatalog.of(List.of()).techniqueFor(Technique.ARAZZO));
   }

   private CompletedWorkflows complete(WorkflowContract contract, WrittenWorkflow... workflows) {
      return designer.complete(new WrittenWorkflows(List.of(workflows), List.of(ORDER_API)),
            new ArazzoContract(contract, rest()), RESOLUTION);
   }

   private static WorkflowContract orders() {
      return contract(creation(), read(List.of()));
   }

   private static WorkflowOperation creation() {
      return operation(CREATE_ORDER, "createOrder", List.of(STATUS),
            List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "CREATED"))));
   }

   private static WorkflowOperation read(List<NamedExample> examples) {
      return operation(GET_ORDER, "getOrder", List.of(STATUS), examples);
   }

   private static RestContract rest() {
      return rest(withExample("string", null, "\"ORD-0\""));
   }

   private static RestContract rest(SchemaSpec orderId) {
      SchemaSpec order = object("id", scalar("string"), "status", scalar("string"), "total", scalar("number"));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("orderId", orderId);
      return new RestContract(ApiIdentity.of("Order API", "1.3"),
            new ContractPaths(new ContractOperations(List.of(rest(CREATE_ORDER, ParameterSpecs.none(), order),
                  rest(GET_ORDER, new ParameterSpecs(parameters), order))), new UnresolvedReferences(List.of())));
   }

   private static ContractOperation rest(String key, ParameterSpecs parameters, SchemaSpec body) {
      return new ContractOperation(new OperationKey(key),
            new OperationSpec(new RequestSpec(parameters, Optional.empty()), new ResponseSpecs(List.of(new ResponseSpec(
                  "200",
                  Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(body), DeclaredExamples.none()))))))));
   }

   private static WrittenWorkflow createThenRead(String criterion) {
      return workflow("place", step("create", "createOrder"), new WrittenStep("read", read(criterion)));
   }

   private static WrittenCall read(String criterion) {
      return new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
            exchange(Map.of("orderId", FROM_CREATE), Map.of(), List.of("$statusCode == 200", criterion)));
   }

   private static String origin(Example example, String path) {
      return example.values().values().stream().filter(trace -> trace.path().text().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError(path + " in " + example.values())).origin().source();
   }

   private static WrittenCall inputRead(String criterion) {
      return new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
            exchange(Map.of("orderId", "$inputs.orderId"), Map.of(), List.of(criterion)));
   }

   private static WrittenCall literalRead(String orderId) {
      return new WrittenCall(new WrittenOperation(Optional.of("getOrder"), Optional.empty()),
            exchange(Map.of("orderId", orderId), Map.of(), List.of(PAID)));
   }

   private static WrittenWorkflow workflow(String id, WrittenStep... steps) {
      return new WrittenWorkflow(id, List.of(steps));
   }

   private static WrittenStep step(String id, String operationId) {
      return new WrittenStep(id, new WrittenCall(new WrittenOperation(Optional.of(operationId), Optional.empty()),
            exchange(Map.of(), Map.of("orderId", "$response.body#/id"), List.of())));
   }

   private static WrittenCall call(String operationId, Map<String, String> parameters) {
      return new WrittenCall(new WrittenOperation(Optional.of(operationId), Optional.empty()),
            exchange(parameters, Map.of(), List.of()));
   }

   private static WrittenExchange exchange(Map<String, String> parameters, Map<String, String> outputs,
         List<String> criteria) {
      return new WrittenExchange(new LinkedHashMap<>(parameters),
            new WrittenResults(new LinkedHashMap<>(outputs), criteria));
   }

   private static StepOutcome outcome(CompletedWorkflows completed, int index) {
      return completed.workflows().getFirst().steps().get(index).outcome();
   }

   private static GivenExample given(CompletedWorkflows completed, int index) {
      return assertInstanceOf(GivenExample.class, outcome(completed, index));
   }
}
