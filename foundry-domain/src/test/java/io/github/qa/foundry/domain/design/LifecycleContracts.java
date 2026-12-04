package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;

/**
 * Contracts as {@code state.transitions v1} reads them (E3.5): operations with
 * their enumerated fields, named examples and links.
 */
final class LifecycleContracts {
   static final EnumeratedField STATUS = new EnumeratedField("status",
         List.of("PENDING", "PAID", "SHIPPED", "CANCELLED"));
   static final WorkflowSource SOURCE = new WorkflowSource("order-api", "../order-api-2.0.yaml");

   private LifecycleContracts() {
   }

   /** Create, pay and ship one order: PENDING → PAID → SHIPPED, read PENDING. */
   static WorkflowContract orders() {
      return contract(
            operation("POST /orders", "createOrder", List.of(STATUS),
                  List.of(example("creee", Map.of(), Map.of("/id", "ORD-1", "/status", "PENDING"))),
                  link("payOrder", "orderId", "$response.body#/id")),
            operation("POST /orders/{orderId}/payments", "payOrder", List.of(STATUS),
                  List.of(example("payee", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "PAID"))),
                  link("shipOrder", "orderId", "$response.body#/id")),
            operation("POST /orders/{orderId}/shipment", "shipOrder", List.of(STATUS),
                  List.of(
                        example("expediee", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "SHIPPED")))),
            operation("GET /orders/{orderId}", "getOrder", List.of(STATUS),
                  List.of(example("lue", Map.of("orderId", "ORD-1"), Map.of("/id", "ORD-1", "/status", "PENDING")))));
   }

   static WorkflowContract contract(WorkflowOperation... operations) {
      return new WorkflowContract(SOURCE, new WorkflowOperations(List.of(operations)));
   }

   static LinkedContract linked(WorkflowContract contract) {
      return new LinkedContract(contract, ProducerLinks.none());
   }

   static WorkflowOperation operation(String key, String identifier, List<EnumeratedField> fields,
         List<NamedExample> examples, ContractLink... links) {
      List<DeclaredParameter> parameters = Pattern.compile("\\{([^}]+)}").matcher(key).results()
            .map(match -> new DeclaredParameter(match.group(1), ParameterPlace.PATH)).toList();
      return new WorkflowOperation(new OperationKey(key),
            new OperationFacts(new OperationAddress(Optional.of(identifier), new DeclaredParameters(parameters)),
                  new OperationBehaviour(
                        new OperationAnswer(Optional.of(new SuccessStatus(key.startsWith("POST /orders ") ? 201 : 200)),
                              new AnswerTerms(new EnumeratedFields(fields), new ContractLinks(Arrays.asList(links)))),
                        new NamedExamples(examples))));
   }

   static NamedExample example(String name, Map<String, String> parameters, Map<String, String> body) {
      return new NamedExample(name, new ExampleScalars(sorted(parameters), sorted(body)));
   }

   static ContractLink link(String target, String parameter, String expression) {
      return new ContractLink(new LinkTarget(Optional.of(target), Optional.empty()),
            List.of(new LinkParameter(parameter, expression)));
   }

   static StateTransition transition(String from, String to) {
      return new StateTransition(from, to);
   }

   private static SequencedMap<String, String> sorted(Map<String, String> values) {
      SequencedMap<String, String> sorted = new LinkedHashMap<>();
      values.keySet().stream().sorted().forEach(key -> sorted.put(key, values.get(key)));
      return sorted;
   }
}
