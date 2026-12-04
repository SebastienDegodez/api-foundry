package io.github.qa.foundry.application.feature.unstableandmaskedfields;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Payments API 1.0 as the scenarios read it, without any example so that no
 * value comes from the contract: reading a payment answers its id, its status
 * (PENDING or PAID), its createdAt (date-time) and its requestId (uuid);
 * creating one sends a customer (email in format email, name) and an IBAN and
 * answers 201 with the payment's id and status.
 */
final class PaymentsContract {
   private static final MediaType JSON = new MediaType("application/json");

   private PaymentsContract() {
   }

   static RestContract contract() {
      SchemaSpec text = scalar(SchemaType.of("string"), EnumeratedValues.none());
      SchemaSpec status = scalar(SchemaType.of("string"),
            new EnumeratedValues(List.of(new ExampleValue("\"PENDING\""), new ExampleValue("\"PAID\""))));
      SequencedMap<String, SchemaSpec> payment = new LinkedHashMap<>();
      payment.put("id", text);
      payment.put("status", status);
      payment.put("createdAt", scalar(new SchemaType("string", "date-time"), EnumeratedValues.none()));
      payment.put("requestId", scalar(new SchemaType("string", "uuid"), EnumeratedValues.none()));
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", scalar(new SchemaType("string", "email"), EnumeratedValues.none()));
      customer.put("name", text);
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer", object(customer));
      order.put("iban", text);
      SequencedMap<String, SchemaSpec> created = new LinkedHashMap<>();
      created.put("id", text);
      created.put("status", status);
      SequencedMap<String, SchemaSpec> id = new LinkedHashMap<>();
      id.put("id", text);
      ContractOperation read = new ContractOperation(new OperationKey("GET /payments/{id}"),
            new OperationSpec(new RequestSpec(new ParameterSpecs(id), Optional.empty()),
                  new ResponseSpecs(List.of(json("200", object(payment))))));
      ContractOperation create = new ContractOperation(new OperationKey("POST /payments"),
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(object(order))),
                  new ResponseSpecs(List.of(json("201", object(created))))));
      return new RestContract(ApiIdentity.of("Payments API", "1.0"),
            new ContractPaths(new ContractOperations(List.of(read, create)), new UnresolvedReferences(List.of())));
   }

   private static ResponseSpec json(String status, SchemaSpec schema) {
      return new ResponseSpec(status,
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(schema), DeclaredExamples.none()))));
   }

   private static SchemaSpec scalar(SchemaType type, EnumeratedValues values) {
      return new SchemaSpec(new DeclaredValues(Optional.empty(), values),
            new SchemaStructure(type, SchemaMembers.none()));
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> properties) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, List.copyOf(properties.keySet())), Optional.empty())));
   }
}
