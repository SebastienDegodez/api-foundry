package io.github.qa.foundry.application.feature.aioutputreuse;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.LengthRange;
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
 * The contract of ai-output-reuse.feature in business words: « Claims API 0.9 »
 * where declaring a claim sends an amount without example nor maximum, and
 * estimating a claim sends a motive without example, so that both are gaps the
 * AI fills. The motive can be limited to a length, the change of contract of
 * AC-03: still a gap, but asked differently.
 */
public final class ClaimsAiContracts {
   public static final OperationKey DECLARE = new OperationKey("POST /claims");
   public static final OperationKey ESTIMATE = new OperationKey("POST /claims/estimates");

   private ClaimsAiContracts() {
   }

   public static OperationKey operation(String businessName) {
      return switch (businessName) {
         case "déclarer un sinistre" -> DECLARE;
         case "estimer un sinistre" -> ESTIMATE;
         default -> throw new IllegalArgumentException("Opération inconnue des scénarios : " + businessName);
      };
   }

   public static ContractDocument document(RestContract contract) {
      return new ContractDocument("claims-api-0.9.yaml", "contrat " + contract.api().displayName());
   }

   /** The contract, its motive limited to this length when one is given. */
   public static RestContract claims(Optional<Integer> motiveLength) {
      SchemaSpec amount = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("number", null), SchemaMembers.none()),
            new SchemaConstraints(new NumericRange(Optional.of(NumericBound.inclusive(new BigDecimal("0.50"))),
                  Optional.empty(), Optional.of(new BigDecimal("0.50"))), Optional.empty()));
      SchemaSpec motive = new SchemaSpec(DeclaredValues.none(),
            new SchemaStructure(new SchemaType("string", null), SchemaMembers.none()), new SchemaConstraints(
                  NumericRange.none(), new LengthRange(Optional.empty(), motiveLength), Optional.empty()));
      return new RestContract(ApiIdentity.of("Claims API", "0.9"),
            new ContractPaths(
                  new ContractOperations(
                        List.of(sending(DECLARE, "amount", amount), sending(ESTIMATE, "motif", motive))),
                  new UnresolvedReferences(List.of())));
   }

   private static ContractOperation sending(OperationKey operation, String field, SchemaSpec schema) {
      SequencedMap<String, SchemaSpec> fields = new LinkedHashMap<>();
      fields.put(field, schema);
      SchemaSpec body = new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(fields, List.of(field)), Optional.empty())));
      return new ContractOperation(operation,
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(body)),
                  new ResponseSpecs(List.of(new ResponseSpec("201", Optional.empty())))));
   }
}
