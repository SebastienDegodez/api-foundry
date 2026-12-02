package io.github.qa.foundry.infrastructure.persistence.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.MicrocksLink;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Clock;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

class FileSetupJournalTest {
   private static final Clock NOON = Clock.fixed(Instant.parse("2026-12-02T12:00:00Z"), ZoneOffset.UTC);

   @TempDir
   Path directory;

   @Test
   void eachFirstLaunchAppendsWhoWhenAndWhatToItsTeamSpaceJournal() throws IOException {
      FileSetupJournal journal = new FileSetupJournal(directory, NOON);

      journal.record(new TeamSpaceId("payments-team"), new SetupAuthor("nadia"), setup(Optional.empty()));
      journal.record(new TeamSpaceId("payments-team"), new SetupAuthor("omar"),
            setup(Optional.of(MicrocksLink.of("https://microcks.preprod.local", "foundry-reader"))));

      assertEquals(
            List.of(
                  "{\"setAt\":\"2026-12-02T12:00:00Z\",\"author\":\"nadia\",\"repository\":\"payments/order-api\","
                        + "\"contractFiles\":\"**/openapi.yaml\",\"delivery\":\"zip\",\"microcks\":\"skipped\"}",
                  "{\"setAt\":\"2026-12-02T12:00:00Z\",\"author\":\"omar\",\"repository\":\"payments/order-api\","
                        + "\"contractFiles\":\"**/openapi.yaml\",\"delivery\":\"zip\","
                        + "\"microcks\":\"https://microcks.preprod.local\"}"),
            Files.readAllLines(directory.resolve("payments-team").resolve("setups.jsonl")));
   }

   private static TeamSetup setup(Optional<MicrocksLink> microcks) {
      return new TeamSetup(new ContractSource(new RepositoryName(Forge.GITHUB, "payments/order-api"),
            new ContractFilePattern("**/openapi.yaml")), new DeliveryPlan(DeliveryChannel.ZIP, microcks));
   }
}
