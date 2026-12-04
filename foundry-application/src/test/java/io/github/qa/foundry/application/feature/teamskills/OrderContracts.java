package io.github.qa.foundry.application.feature.teamskills;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredValues;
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
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The contract of team-skills.feature in business words: « API Order » where
 * creating a contract sends a {@code contractNumber} and a
 * {@code paymentReference}, two texts without example, format, pattern or
 * dictionary: gaps that no rank of PRD §9 before the AI fills, so that only the
 * skills decide their shape.
 */
final class OrderContracts {
   static final OperationKey CREATE_CONTRACT = new OperationKey("POST /contracts");

   private OrderContracts() {
   }

   static OperationKey operation(String businessName) {
      if (!"créer un contrat".equals(businessName)) {
         throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      }
      return CREATE_CONTRACT;
   }

   static ContractDocument document(RestContract contract) {
      return new ContractDocument(contract.api().displayName() + ".yaml", "contrat " + contract.api().displayName());
   }

   static RestContract orderWithTwoTextsWithoutExample(String first, String second) {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put(first, text());
      fields.put(second, text());
      SchemaSpec contract = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(fields, List.of(first, second)), Optional.empty())));
      return new RestContract(ApiIdentity.of("API Order", "1.3"),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(CREATE_CONTRACT,
                        new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(contract)),
                              new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty()))))))),
                  new UnresolvedReferences(List.of())));
   }

   private static SchemaSpec text() {
      return new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("string", null), SchemaMembers.none()), SchemaConstraints.none());
   }
}
