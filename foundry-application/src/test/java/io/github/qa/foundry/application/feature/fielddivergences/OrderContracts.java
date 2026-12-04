package io.github.qa.foundry.application.feature.fielddivergences;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredHeaders;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.NumericBound;
import io.github.qa.foundry.domain.design.NumericRange;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaConstraints;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.math.BigDecimal;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The contracts of the scenarios as the contract reader gives them to Test
 * design: Order API 1.3, whose {@code POST /orders} requires {@code customer}
 * with {@code customer.id} and {@code customer.email} (an email), bounds
 * {@code total} between 0 and 100000 and answers 201 with a {@code status}
 * among PENDING and PAID, declaring no response header; whose
 * {@code GET /orders/{orderId}} reads an order. Shop API 1.0, whose
 * {@code POST /baskets} answers 201. The real reader is proven by the
 * foundry-infrastructure and foundry-app tests.
 */
public final class OrderContracts {
   public static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   static final ApiIdentity SHOP_API = ApiIdentity.of("Shop API", "1.0");
   static final OperationKey CREATE_ORDER = new OperationKey("POST /orders");
   static final OperationKey READ_ORDER = new OperationKey("GET /orders/{orderId}");
   static final OperationKey CREATE_BASKET = new OperationKey("POST /baskets");

   private OrderContracts() {
   }

   public static RestContract orderApi() {
      SchemaSpec customer = object(properties("id", scalar("string", null), "email", scalar("string", "email")),
            List.of("id", "email"));
      SchemaSpec total = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("number"), SchemaMembers.none()),
            new SchemaConstraints(new NumericRange(Optional.of(NumericBound.inclusive(BigDecimal.ZERO)),
                  Optional.of(NumericBound.inclusive(new BigDecimal("100000")))), Optional.empty()));
      SchemaSpec order = object(properties("customer", customer, "total", total), List.of("customer"));
      SchemaSpec status = new SchemaSpec(
            new DeclaredValues(Optional.empty(),
                  new EnumeratedValues(List.of(new ExampleValue("\"PENDING\""), new ExampleValue("\"PAID\"")))),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));
      SchemaSpec answered = object(properties("id", scalar("string", null), "status", status), List.of("id"));
      SequencedMap<String, SchemaSpec> orderId = new LinkedHashMap<>();
      orderId.put("orderId", scalar("string", null));
      ContractOperation create = new ContractOperation(CREATE_ORDER,
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(order)), new ResponseSpecs(
                  List.of(json("201", answered), new ResponseSpec("400", Optional.empty())), DeclaredHeaders.none())));
      ContractOperation read = new ContractOperation(READ_ORDER,
            new OperationSpec(new RequestSpec(new ParameterSpecs(orderId), Optional.empty()),
                  new ResponseSpecs(List.of(json("200", answered)), DeclaredHeaders.none())));
      return contract(ORDER_API, List.of(create, read));
   }

   static RestContract shopApi() {
      ContractOperation create = new ContractOperation(CREATE_BASKET, new OperationSpec(
            new RequestSpec(ParameterSpecs.none(), Optional.empty()),
            new ResponseSpecs(List.of(json("201", object(new LinkedHashMap<>(), List.of()))), DeclaredHeaders.none())));
      return contract(SHOP_API, List.of(create));
   }

   private static RestContract contract(ApiIdentity api, List<ContractOperation> operations) {
      return new RestContract(api,
            new ContractPaths(new ContractOperations(operations), new UnresolvedReferences(List.of())));
   }

   private static ResponseSpec json(String status, SchemaSpec schema) {
      return new ResponseSpec(status, Optional.of(new DeclaredContent(new MediaType("application/json"),
            new BodySpec(Optional.of(schema), DeclaredExamples.none()))));
   }

   private static SchemaSpec scalar(String type, String format) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.none()));
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> properties, List<String> required) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, required), Optional.empty())));
   }

   private static SequencedMap<String, SchemaSpec> properties(String first, SchemaSpec firstSchema, String second,
         SchemaSpec secondSchema) {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put(first, firstSchema);
      properties.put(second, secondSchema);
      return properties;
   }
}
