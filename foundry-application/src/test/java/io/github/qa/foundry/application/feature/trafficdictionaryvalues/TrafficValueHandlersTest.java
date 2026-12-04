package io.github.qa.foundry.application.feature.trafficdictionaryvalues;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.feature.teammemory.RecordedMemoryJournal;
import io.github.qa.foundry.application.teamcontext.api.DiscardTeamValue;
import io.github.qa.foundry.application.teamcontext.api.DiscardTeamValueHandler;
import io.github.qa.foundry.application.teamcontext.api.DiscardedValue;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValues;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValuesHandler;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotFound;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * Team context's side of the values observed in traffic (E4.7): a dictionary
 * revised with one more value, the discards shared with the team memory, and
 * what is refused without being written.
 */
class TrafficValueHandlersTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");

   private final DictionaryTeamFolder folder = new DictionaryTeamFolder();
   private final RecordedMemoryJournal journal = new RecordedMemoryJournal();
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder, folder, journal);

   @Test
   void revisesTheDictionaryWithTheValueAsItsLastLine() {
      folder.dictionary(TEAM, "order-status.csv", "status", List.of("PENDING", "PAID"));

      assertEquals(new TeamFolderRevision(".foundry/dictionaries/order-status.csv", "status\nPENDING\nPAID\n",
            "status\nPENDING\nPAID\nSHIPPED\n"), revise.dictionaryValue(TEAM, "order-status.csv", "SHIPPED"));
   }

   @Test
   void addsTheValueToACsvDictionaryWhoseBlankLinesAreKept() {
      folder.dictionaryText(TEAM, "order-status.csv", "status\r\nPENDING\r\n\r\nPAID\r\n\r\n");

      assertEquals("status\r\nPENDING\r\n\r\nPAID\r\n\r\nSHIPPED\r\n",
            revise.dictionaryValue(TEAM, "order-status.csv", "SHIPPED").revised());
   }

   @Test
   void addsTheValueToADictionaryOfMixedLineEndingsKeepingEveryByte() {
      folder.dictionaryText(TEAM, "order-status.csv", "status\r\nPENDING\nPAID\r\n");
      folder.dictionaryText(TEAM, "order-states.csv", "status\r\nPENDING\r\nPAID");
      folder.dictionaryText(TEAM, "order-steps.csv", "status\nPENDING\r\nPAID\n");

      assertEquals("status\r\nPENDING\nPAID\r\nSHIPPED\r\n",
            revise.dictionaryValue(TEAM, "order-status.csv", "SHIPPED").revised());
      assertEquals("status\r\nPENDING\r\nPAID\r\nSHIPPED\r\n",
            revise.dictionaryValue(TEAM, "order-states.csv", "SHIPPED").revised());
      assertEquals("status\nPENDING\r\nPAID\nSHIPPED\n",
            revise.dictionaryValue(TEAM, "order-steps.csv", "SHIPPED").revised());
   }

   @Test
   void addsTheValueToAYamlDictionaryWhoseBlankLinesAreKept() {
      folder.dictionaryText(TEAM, "order-status.yaml", "status:\n    - PENDING\n\n    - PAID\n\n");

      assertEquals("status:\n    - PENDING\n\n    - PAID\n\n    - SHIPPED\n",
            revise.dictionaryValue(TEAM, "order-status.yaml", "SHIPPED").revised());
   }

   @Test
   void refusesADictionaryTheTeamSpaceDoesNotHaveOrAValueNoDictionaryCouldHold() {
      folder.dictionary(TEAM, "order-status.csv", "status", List.of("PAID"));

      assertThrows(DictionaryNotFound.class, () -> revise.dictionaryValue(TEAM, " ", "SHIPPED"));
      assertThrows(DictionaryNotFound.class, () -> revise.dictionaryValue(TEAM, null, "SHIPPED"));
      assertThrows(DictionaryNotFound.class, () -> revise.dictionaryValue(TEAM, "other.csv", "SHIPPED"));
      assertThrows(DictionaryNotFound.class,
            () -> revise.dictionaryValue(new TeamSpaceId("claims-team"), "order-status.csv", "SHIPPED"));
      assertThrows(DictionaryNotReadable.class, () -> revise.dictionaryValue(TEAM, "order-status.csv", "A\nB"));
      assertThrows(DictionaryNotReadable.class, () -> revise.dictionaryValue(TEAM, "order-status.csv", null));
   }

   @Test
   void discardsAValueForGoodAndGivesItBack() {
      new DiscardTeamValueHandler(journal).handle(new DiscardTeamValue(TEAM, "order.status", "DELAYED", "Claire"));

      assertEquals(List.of(new DiscardedValue("order.status", "DELAYED")),
            new RetrieveDiscardedValuesHandler(journal).handle(new RetrieveDiscardedValues(TEAM)));
      assertEquals(List.of(), new RetrieveDiscardedValuesHandler(journal)
            .handle(new RetrieveDiscardedValues(new TeamSpaceId("claims-team"))));
      assertEquals(List.of("Claire"), journal.authors());
   }

   @Test
   void refusesToDiscardAValueOutOfBoundsAndRecordsNothing() {
      DiscardTeamValueHandler discard = new DiscardTeamValueHandler(journal);

      assertThrows(LearnedValueNotFound.class,
            () -> discard.handle(new DiscardTeamValue(TEAM, "order status", "DELAYED", "Claire")));
      assertEquals(List.of(), journal.authors());
   }
}
