package io.github.qa.foundry.infrastructure.persistence.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.proposal.ChangedContract;
import io.github.qa.foundry.domain.proposal.ContractChange;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered.DeliveredBy;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.PullRequestAddress;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Instant;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The contract changes journal on disk (E1.13, PRD §11 Audit, §11 Isolation).
 */
class FileContractChangeJournalTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @TempDir
   Path directory;

   @Test
   void keepsADeliveryAcrossARestartAndReadsOnlyItsOwnTeamSpace() {
      ContractChangeDelivered delivered = new ContractChangeDelivered(
            new ChangedContract(ContractChange.UPDATE, new DocumentPath("openapi.yaml")),
            new DeliveredBy(new PullRequestAddress("https://github.com/payments/order-api/pull/44"),
                  new DecisionStamp(new Reviewer("ines"), Instant.parse("2026-12-04T10:00:00Z"))));

      new FileContractChangeJournal(directory).record(PAYMENTS, delivered);

      assertEquals(List.of(delivered), new FileContractChangeJournal(directory).deliveries(PAYMENTS));
      assertEquals(List.of(), new FileContractChangeJournal(directory).deliveries(new TeamSpaceId("claims-team")));
   }

   @Test
   void skipsALineItCannotReadAndIgnoresUnknownFields() throws IOException {
      Path file = directory.resolve(PAYMENTS.value()).resolve("contract-changes.jsonl");
      Files.createDirectories(file.getParent());
      Files.writeString(file, "{torn\n"
            + "{\"change\":\"merge\",\"file\":\"a\",\"address\":\"x\",\"reviewer\":\"r\",\"deliveredAt\":\"2026-12-04T10:00:00Z\"}\n"
            + "{\"change\":\"correction\",\"file\":\"openapi.yaml\",\"address\":\"https://github.com/o/r/pull/1\","
            + "\"reviewer\":\"ines\",\"deliveredAt\":\"2026-12-04T10:00:00Z\",\"later\":1}\n");

      List<ContractChangeDelivered> read = new FileContractChangeJournal(directory).deliveries(PAYMENTS);

      assertEquals(List.of("https://github.com/o/r/pull/1"),
            read.stream().map(delivered -> delivered.delivered().address().value()).toList());
   }
}
