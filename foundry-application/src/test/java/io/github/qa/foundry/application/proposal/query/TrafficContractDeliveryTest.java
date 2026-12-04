package io.github.qa.foundry.application.proposal.query;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.SourceContract;
import java.util.List;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The file of a contract consolidated from traffic is named after the key of
 * its flow, in ASCII so that the name holds in any header; the checks read the
 * document as the contract of the delivery.
 */
class TrafficContractDeliveryTest {
   @ParameterizedTest
   @CsvSource(value = {"orders-svc|orders-svc.openapi.yaml", "café-svc|caf--svc.openapi.yaml", "a9_z|a9-z.openapi.yaml",
         "''|traffic.openapi.yaml"}, delimiter = '|')
   void theFileIsNamedAfterTheKeyOfItsFlow(String flow, String file) {
      TrafficContractDelivery delivery = new TrafficContractDelivery(contract(flow));

      assertEquals(file, delivery.file());
      DeliveryCandidate candidate = delivery.candidate();
      assertEquals(new SourceContract(file, "openapi: 3.1.0\n"), candidate.contract().orElseThrow());
      assertEquals(file, candidate.content().description().title().value());
   }

   private static ConsolidatedContract contract(String flow) {
      return new ConsolidatedContract(flow, List.of(), List.of(), List.of(), 0, List.of(), 0, "openapi: 3.1.0\n");
   }
}
