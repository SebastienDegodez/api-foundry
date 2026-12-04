package io.github.qa.foundry.application.feature.aigapfilling;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.ExampleValue;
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
 * The contract of ai-gap-filling.feature in business words: « API Pastry 2.0 »
 * where creating a pastry sends a name its contract declares and a price
 * without example, without maximum and without dictionary. The price is a
 * number from 0.50 by steps of 0.50, so that both the AI's 12.50 and the
 * generators' 42.50 of the story's examples are prices the contract accepts;
 * only the missing example and maximum decide the outcome.
 */
public final class AiContracts {
   public static final OperationKey CREATE_PASTRY = new OperationKey("POST /pastry");

   private AiContracts() {
   }

   public static OperationKey operation(String businessName) {
      if (!"créer une pâtisserie".equals(businessName)) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return CREATE_PASTRY;
   }

   public static ContractDocument document(RestContract contract) {
      return new ContractDocument(contract.api().displayName() + ".yaml", "contrat " + contract.api().displayName());
   }

   public static RestContract pastryWithAPriceWithoutMaximum() {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put("name",
            new SchemaSpec(
                  new DeclaredValues(Optional.of(new ExampleValue("\"Millefeuille\"")),
                        new EnumeratedValues(List.of())),
                  new SchemaStructure(new SchemaType("string", null), SchemaMembers.none()), SchemaConstraints.none()));
      fields.put("price",
            new SchemaSpec(DeclaredValues.none(),
                  new SchemaStructure(new SchemaType("number", null), SchemaMembers.none()),
                  new SchemaConstraints(new NumericRange(Optional.of(NumericBound.inclusive(new BigDecimal("0.50"))),
                        Optional.empty(), Optional.of(new BigDecimal("0.50"))), Optional.empty())));
      SchemaSpec pastry = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(fields, List.of("name", "price")), Optional.empty())));
      return new RestContract(ApiIdentity.of("API Pastry", "2.0"),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(CREATE_PASTRY,
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(pastry)),
                              new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty()))))))),
                  new UnresolvedReferences(List.of())));
   }
}
