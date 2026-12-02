package io.github.qa.foundry.application.feature.valueresolution;

import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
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
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the contracts of value-resolution.feature in business words: « API
 * Pastry 2.0 » with its pastry of five fields, « Order API 1.3 » with a
 * customer email and a payment IBAN. Only the values the steps name decide an
 * outcome; the others (a description, the sizes, the statuses) only give each
 * field a contract value.
 */
final class ValueContracts {
   static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");
   static final OperationKey UPDATE_PASTRY = new OperationKey("PATCH /pastry/{name}");
   static final OperationKey CREATE_ORDER = new OperationKey("POST /orders");
   static final List<String> PASTRY_FIELDS = List.of("name", "price", "description", "size", "status");

   private static final Map<String, OperationKey> OPERATIONS = Map.of("lire une pâtisserie", READ_PASTRY,
         "modifier une pâtisserie", UPDATE_PASTRY, "créer une commande", CREATE_ORDER);
   private static final MediaType JSON = new MediaType("application/json");

   private ValueContracts() {
   }

   static OperationKey operation(String businessName) {
      OperationKey key = OPERATIONS.get(businessName);
      if (key == null) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return key;
   }

   static ContractDocument document(RestContract contract) {
      return new ContractDocument(contract.api().displayName() + ".yaml", "contrat " + contract.api().displayName());
   }

   /**
    * API Pastry 2.0: reading and changing a pastry whose price declares the
    * example and range a step names, and whose object requires these fields.
    */
   static RestContract pastry(String priceExample, String minimum, String maximum, List<String> required) {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put("name", scalar("string", null, Optional.of("\"Millefeuille\""), List.of(), SchemaConstraints.none()));
      fields.put("price",
            scalar("number", null, Optional.of(priceExample), List.of(),
                  new SchemaConstraints(
                        new NumericRange(Optional.of(NumericBound.inclusive(new BigDecimal(minimum))),
                              Optional.of(NumericBound.inclusive(new BigDecimal(maximum))), Optional.empty()),
                        Optional.empty())));
      fields.put("description", scalar("string", null, Optional.of("\"Pâte feuilletée et crème pâtissière\""),
            List.of(), SchemaConstraints.none()));
      fields.put("size",
            scalar("string", null, Optional.empty(), List.of("\"S\"", "\"M\"", "\"L\""), SchemaConstraints.none()));
      fields.put("status", scalar("string", null, Optional.empty(), List.of("\"AVAILABLE\"", "\"SOLD_OUT\""),
            SchemaConstraints.none()));
      SchemaSpec pastry = object(fields, required);
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name",
            scalar("string", null, Optional.of("\"Millefeuille\""), List.of(), SchemaConstraints.none()));
      return contract("API Pastry", "2.0",
            new ContractOperation(READ_PASTRY,
                  new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()), ok(pastry))),
            new ContractOperation(UPDATE_PASTRY,
                  new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.of(pastry)), ok(pastry))));
   }

   /**
    * Order API 1.3: creating an order whose customer email (format email) and
    * payment IBAN declare no example.
    */
   static RestContract order() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", scalar("string", "email", Optional.empty(), List.of(), SchemaConstraints.none()));
      SequencedMap<String, SchemaSpec> payment = new LinkedHashMap<>();
      payment.put("iban", scalar("string", null, Optional.empty(), List.of(), SchemaConstraints.none()));
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer", object(customer, List.of()));
      order.put("payment", object(payment, List.of()));
      return contract("Order API", "1.3",
            new ContractOperation(CREATE_ORDER,
                  new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(object(order, List.of()))),
                        new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty()))))));
   }

   private static RestContract contract(String name, String version, ContractOperation... operations) {
      return new RestContract(ApiIdentity.of(name, version),
            new ContractPaths(new ContractOperations(List.of(operations)), new UnresolvedReferences(List.of())));
   }

   private static ResponseSpecs ok(SchemaSpec body) {
      return new ResponseSpecs(List.of(new ResponseSpec("200",
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(body), DeclaredExamples.none()))))));
   }

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> fields, List<String> required) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(fields, required), Optional.empty())));
   }

   private static SchemaSpec scalar(String type, String format, Optional<String> example, List<String> enumeration,
         SchemaConstraints constraints) {
      return new SchemaSpec(
            new DeclaredValues(example.map(ExampleValue::new),
                  new EnumeratedValues(enumeration.stream().map(ExampleValue::new).toList())),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.none()), constraints);
   }
}
