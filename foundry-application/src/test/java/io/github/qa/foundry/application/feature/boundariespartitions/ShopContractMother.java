package io.github.qa.foundry.application.feature.boundariespartitions;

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
import io.github.qa.foundry.domain.design.LengthRange;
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
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * Builds the contract of the scenarios, in business words: one operation that
 * declares a success response and an error response, and whose request body
 * holds the one field the scenario names, with the constraint it names. The API
 * (« Shop API 1.0 »), the operation ({@code POST /orders}) and the media type
 * decide no outcome the scenarios assert.
 */
final class ShopContractMother {
   static final OperationKey OPERATION = new OperationKey("POST /orders");
   static final ContractDocument DOCUMENT = new ContractDocument("shop-api-1.0.yaml", "contrat Shop API 1.0");

   private static final SchemaSpec OBJECT = new SchemaSpec(DeclaredValues.none(),
         new SchemaStructure(SchemaType.of("object"), SchemaMembers.none()));

   private ShopContractMother() {
   }

   /** A number field declared between two inclusive bounds. */
   static SchemaSpec numberBetween(String minimum, String maximum) {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("number"), SchemaMembers.none()),
            new SchemaConstraints(
                  new NumericRange(Optional.of(new NumericBound(new BigDecimal(minimum), false)),
                        Optional.of(new NumericBound(new BigDecimal(maximum), false))),
                  LengthRange.none(), Optional.empty()));
   }

   /** A string field limited to the listed values. */
   static SchemaSpec stringAmong(String... values) {
      return new SchemaSpec(
            new DeclaredValues(Optional.empty(),
                  new EnumeratedValues(
                        Arrays.stream(values).map(value -> new ExampleValue("\"" + value + "\"")).toList())),
            new SchemaStructure(SchemaType.of("string"), SchemaMembers.none()));
   }

   /** An integer field without minimum or maximum. */
   static SchemaSpec unboundedInteger() {
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("integer"), SchemaMembers.none()));
   }

   /**
    * The contract: one operation whose body holds the one field, declaring the
    * success and the error statuses given.
    */
   static RestContract withField(String field, SchemaSpec schema, String successStatus, String errorStatus) {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      properties.put(field, schema);
      SchemaSpec body = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(properties, List.of(field)), Optional.empty())));
      ContractOperation operation = new ContractOperation(OPERATION,
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
                  new ResponseSpecs(List.of(response(successStatus), response(errorStatus)))));
      return new RestContract(ApiIdentity.of("Shop API", "1.0"),
            new ContractPaths(new ContractOperations(List.of(operation)), new UnresolvedReferences(List.of())));
   }

   private static ResponseSpec response(String status) {
      return new ResponseSpec(status, Optional.of(new DeclaredContent(new MediaType("application/json"),
            new BodySpec(Optional.of(OBJECT), DeclaredExamples.none()))));
   }
}
