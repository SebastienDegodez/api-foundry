package io.github.qa.foundry.application.feature.dictionaries;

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
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the contracts of dictionaries.feature in business words: « API Pastry
 * 2.0 » whose pastry name declares no example, « Order API 1.3 » whose customer
 * postal code declares none and which has no VAT number. Only the fields the
 * steps name decide an outcome; the price and the email are there to make the
 * contract realistic and take their value from another rank.
 */
final class DictionaryContracts {
   static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");
   static final OperationKey CREATE_ORDER = new OperationKey("POST /orders");

   private static final Map<String, OperationKey> OPERATIONS = Map.of("lire une pâtisserie", READ_PASTRY,
         "créer une commande", CREATE_ORDER);
   private static final MediaType JSON = new MediaType("application/json");

   private DictionaryContracts() {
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
    * API Pastry 2.0: reading a pastry whose name declares no example, in its path
    * as in its response (which reuses the name the request gives), and whose price
    * declares 4.4.
    */
   static RestContract pastryWithoutNameExample() {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put("name", scalar("string", null, Optional.empty()));
      fields.put("price", scalar("number", null, Optional.of("4.4")));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      parameters.put("name", scalar("string", null, Optional.empty()));
      return contract("API Pastry", "2.0", new ContractOperation(READ_PASTRY,
            new OperationSpec(new RequestSpec(new ParameterSpecs(parameters), Optional.empty()), ok(object(fields)))));
   }

   /**
    * Order API 1.3: creating an order whose customer has an email and a postal
    * code without example, and whose payment has an IBAN; no field is named
    * vatNumber.
    */
   static RestContract order() {
      SequencedMap<String, SchemaSpec> customer = new LinkedHashMap<>();
      customer.put("email", scalar("string", "email", Optional.empty()));
      customer.put("postalCode", scalar("string", null, Optional.empty()));
      SequencedMap<String, SchemaSpec> payment = new LinkedHashMap<>();
      payment.put("iban", scalar("string", null, Optional.empty()));
      SequencedMap<String, SchemaSpec> order = new LinkedHashMap<>();
      order.put("customer", object(customer));
      order.put("payment", object(payment));
      return contract("Order API", "1.3",
            new ContractOperation(CREATE_ORDER,
                  new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(object(order))),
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

   private static SchemaSpec object(SequencedMap<String, SchemaSpec> fields) {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(SchemaType.of("object"), new SchemaMembers(new Properties(fields), Optional.empty())));
   }

   private static SchemaSpec scalar(String type, String format, Optional<String> example) {
      return new SchemaSpec(new DeclaredValues(example.map(ExampleValue::new), EnumeratedValues.none()),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.none()));
   }
}
