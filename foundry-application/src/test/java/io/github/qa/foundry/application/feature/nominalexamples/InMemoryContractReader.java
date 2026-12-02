package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.RestContract;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;

/**
 * In-memory double of the contract reader: answers the REST contract a scenario
 * prepared for a document, or refuses a document the scenario declared
 * non-REST. The real swagger-parser reader is proven by the foundry-app
 * integration tests.
 */
public final class InMemoryContractReader implements ContractReader {
   private final Map<String, RestContract> contracts = new HashMap<>();
   private final Set<String> nonRestDocuments = new HashSet<>();

   public void prepare(String documentName, RestContract contract) {
      contracts.put(documentName, contract);
   }

   void declareNonRest(String documentName) {
      nonRestDocuments.add(documentName);
   }

   @Override
   public RestContract read(ContractDocument document) {
      if (nonRestDocuments.contains(document.name())) {
         throw new ContractNotSupported(document.name());
      }
      return contracts.get(document.name());
   }
}
