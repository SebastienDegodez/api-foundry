package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.feature.teammemory.MemoryTeamFolder;
import io.github.qa.foundry.application.feature.teammemory.RecordedMemoryJournal;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrection;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValue;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValueHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemory;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemoryHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview.PromotedFile;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview.ProposedValue;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.port.TeamMemoryFull;
import io.github.qa.foundry.domain.teamcontext.TeamMemory;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.MemoryFileNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * The memory of a team space (E4.2, PRD H1) through its use cases: what a
 * correction teaches, the values shown and their order, the discard, and the
 * revision of a memory file a promotion carries to its pull request.
 */
class TeamMemoryHandlersTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-qa-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final String PATH = "response.body[0].customer.id";

   private final RecordedMemoryJournal journal = new RecordedMemoryJournal();
   private final MemoryTeamFolder folder = new MemoryTeamFolder();
   private final RememberCorrectionHandler remember = new RememberCorrectionHandler(journal);
   private final RetrieveTeamMemoryHandler retrieve = new RetrieveTeamMemoryHandler(journal, folder);
   private final DiscardLearnedValueHandler discard = new DiscardLearnedValueHandler(journal, folder);
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder, folder, journal);

   @Test
   void eachCorrectionIsOneConfirmationByItsAuthor() {
      correct(PAYMENTS, "\"CUS-20931\"", 2);
      remember.handle(new RememberCorrection(PAYMENTS, "p-karim", PATH, "\"CUS-20931\"", "karim"));

      assertEquals(new TeamMemoryOverview(List.of(new ProposedValue("customer.id", "CUS-20931", 3)), List.of(), 3),
            retrieve.handle(new RetrieveTeamMemory(PAYMENTS)));
      assertEquals(List.of("claire", "claire", "karim"), journal.authors());
      assertEquals(new TeamMemoryOverview(List.of(), List.of(), 3), retrieve.handle(new RetrieveTeamMemory(CLAIMS)));
   }

   // « dans 3 propositions »: three corrections in one proposal are one
   // confirmation
   @Test
   void threeCorrectionsInOneProposalAreOneConfirmation() {
      IntStream.range(0, 3)
            .forEach(time -> remember.handle(new RememberCorrection(PAYMENTS, "p1", PATH, "\"CUS-20931\"", "claire")));
      remember.handle(new RememberCorrection(PAYMENTS, "p2", PATH, "\"CUS-20931\"", "claire"));

      assertEquals(List.of(), retrieve.handle(new RetrieveTeamMemory(PAYMENTS)).proposed());
      assertEquals(4, journal.memory(PAYMENTS).entries().size());
   }

   // A field named after the field's file but holding another key is not
   // overwritten: the promotion creates the next free name
   @Test
   void aPromotionDoesNotOverwriteAFileOfTheSameNameHoldingAnotherField() {
      folder.store(PAYMENTS, "order.status.yaml", "status", List.of("NEW"));
      correctStatus(3);

      assertEquals(
            new TeamFolderRevision(".foundry/memory/order.status-2.yaml", "", "order.status:\n  - \"SOLD OUT\"\n"),
            revise.memory(PAYMENTS, "order.status", "SOLD OUT"));
   }

   @Test
   void aCorrectionThatTeachesNothingOrADiscardedValueIsNotRecorded() {
      remember.handle(new RememberCorrection(PAYMENTS, "p1", "request.body.password", "\"Secret-123\"", "claire"));
      remember.handle(new RememberCorrection(PAYMENTS, "p2", PATH, "\"***\"", "claire"));
      journal.record(PAYMENTS, MemoryEntry.discarded(learned("CUS-00000")), "claire");
      remember.handle(new RememberCorrection(PAYMENTS, "p3", PATH, "\"CUS-00000\"", "claire"));

      assertEquals(List.of(MemoryEntry.discarded(learned("CUS-00000"))), journal.memory(PAYMENTS).entries());
   }

   @Test
   void atMostFiftyValuesAreShownAndThePromotedFilesListed() {
      IntStream.range(0, 60).forEach(index -> correct(PAYMENTS, "\"CUS-" + (100 + index) + "\"", 3));
      folder.store(PAYMENTS, "customers.yaml", "customer.id", List.of("CUS-10001", "CUS-10002"));

      TeamMemoryOverview overview = retrieve.handle(new RetrieveTeamMemory(PAYMENTS));

      assertEquals(50, overview.proposed().size());
      assertEquals(new ProposedValue("customer.id", "CUS-100", 3), overview.proposed().getFirst());
      assertEquals(List.of(new PromotedFile("customers.yaml", "customer.id", 2)), overview.promoted());
   }

   @Test
   void aDiscardedValueIsRecordedByItsAuthorAndNoLongerProposed() {
      correct(PAYMENTS, "\"CUS-00000\"", 3);

      discard.handle(new DiscardLearnedValue(PAYMENTS, "customer.id", "CUS-00000", "karim"));

      assertEquals(MemoryEntry.discarded(learned("CUS-00000")), journal.memory(PAYMENTS).entries().getLast());
      assertEquals("karim", journal.authors().getLast());
      assertEquals(List.of(), retrieve.handle(new RetrieveTeamMemory(PAYMENTS)).proposed());
   }

   @Test
   void onlyAValueTheTeamSpaceProposesIsDiscarded() {
      correct(PAYMENTS, "\"CUS-00000\"", 2);
      correct(PAYMENTS, "\"CUS-20931\"", 3);

      LearnedValueNotFound below = assertThrows(LearnedValueNotFound.class,
            () -> discard.handle(new DiscardLearnedValue(PAYMENTS, "customer.id", "CUS-00000", "karim")));
      assertThrows(LearnedValueNotFound.class,
            () -> discard.handle(new DiscardLearnedValue(CLAIMS, "customer.id", "CUS-20931", "karim")));
      assertThrows(LearnedValueNotFound.class,
            () -> discard.handle(new DiscardLearnedValue(PAYMENTS, "customer id", "CUS-20931", "karim")));
      assertEquals("customer.id", below.field());
      assertEquals("CUS-00000", below.value());
      assertEquals(5, journal.memory(PAYMENTS).entries().size());
   }

   // A memory whose discards reached their bound refuses the discard, naming the
   // team space, and the value stays proposed
   @Test
   void aDiscardAMemoryCanNoLongerKeepIsRefusedNamingTheTeamSpace() {
      correct(PAYMENTS, "\"CUS-00000\"", 3);
      MemoryJournal full = new MemoryJournal() {
         @Override
         public void record(TeamSpaceId teamSpaceId, MemoryEntry entry, String author) {
            throw new TeamMemoryFull(teamSpaceId);
         }

         @Override
         public TeamMemory memory(TeamSpaceId teamSpaceId) {
            return journal.memory(teamSpaceId);
         }
      };

      TeamMemoryFull refused = assertThrows(TeamMemoryFull.class, () -> new DiscardLearnedValueHandler(full, folder)
            .handle(new DiscardLearnedValue(PAYMENTS, "customer.id", "CUS-00000", "karim")));

      assertEquals(PAYMENTS, refused.teamSpaceId());
      assertEquals(List.of("CUS-00000"),
            retrieve.handle(new RetrieveTeamMemory(PAYMENTS)).proposed().stream().map(ProposedValue::value).toList());
   }

   @Test
   void aPromotionAddsTheValueToTheFileOfItsField() {
      folder.store(PAYMENTS, "customers.yaml", "customer.id", List.of("CUS-10001"));
      correct(PAYMENTS, "\"CUS-20931\"", 3);

      assertEquals(new TeamFolderRevision(".foundry/memory/customers.yaml", "customer.id:\n  - CUS-10001\n",
            "customer.id:\n  - CUS-10001\n  - CUS-20931\n"), revise.memory(PAYMENTS, "customer.id", "CUS-20931"));
   }

   @Test
   void aPromotionWithoutFileForItsFieldCreatesOne() {
      remember.handle(
            new RememberCorrection(PAYMENTS, "status-1", "request.body.order.status", "\"SOLD OUT\"", "claire"));
      remember.handle(
            new RememberCorrection(PAYMENTS, "status-2", "request.body.order.status", "\"SOLD OUT\"", "claire"));
      remember.handle(
            new RememberCorrection(PAYMENTS, "status-3", "request.body.order.status", "\"SOLD OUT\"", "claire"));

      assertEquals(new TeamFolderRevision(".foundry/memory/order.status.yaml", "", "order.status:\n  - \"SOLD OUT\"\n"),
            revise.memory(PAYMENTS, "order.status", "SOLD OUT"));
   }

   @Test
   void onlyAProposedValueIsPromoted() {
      correct(PAYMENTS, "\"CUS-20931\"", 3);
      folder.store(PAYMENTS, "customers.yaml", "customer.id", List.of("CUS-20931"));

      assertThrows(LearnedValueNotFound.class, () -> revise.memory(PAYMENTS, "customer.id", "CUS-20931"));
      assertThrows(LearnedValueNotFound.class, () -> revise.memory(CLAIMS, "customer.id", "CUS-20931"));
      assertThrows(LearnedValueNotFound.class,
            () -> new ReviseTeamFolder(folder).memory(PAYMENTS, "customer.id", "CUS-20931"));
   }

   @Test
   void aRevisedFileAGenerationCouldNotReadIsRefused() {
      folder.store(PAYMENTS, "customers.yaml", "customer.id", List.of("CUS-10001"));
      correct(PAYMENTS, "\"CUS-20931\"", 3);
      assertEquals(new DictionaryName("customers.yaml"),
            assertThrows(MemoryFileNotReadable.class,
                  () -> new ReviseTeamFolder(new BrokenFiles(folder), folder, journal).memory(PAYMENTS, "customer.id",
                        "CUS-20931"))
                  .name());
   }

   private void correctStatus(int times) {
      IntStream.range(0, times).forEach(time -> remember.handle(
            new RememberCorrection(PAYMENTS, "status-" + time, "request.body.order.status", "\"SOLD OUT\"", "claire")));
   }

   private void correct(TeamSpaceId teamSpace, String json, int times) {
      IntStream.range(0, times).forEach(
            time -> remember.handle(new RememberCorrection(teamSpace, "proposal-" + time, PATH, json, "claire")));
   }

   /** The files of a folder whose every dictionary text is unreadable. */
   private record BrokenFiles(TeamFolderFiles files) implements TeamFolderFiles {
      @Override
      public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
         return files.dictionaryText(teamSpaceId, dictionary);
      }

      @Override
      public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
         return files.configurationText(teamSpaceId);
      }

      @Override
      public Optional<String> memoryText(TeamSpaceId teamSpaceId, DictionaryName file) {
         return files.memoryText(teamSpaceId, file);
      }

      @Override
      public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
         throw new DictionaryNotReadable(dictionary);
      }
   }

   private static LearnedValue learned(String value) {
      return LearnedValue.named("customer.id", value).orElseThrow();
   }
}
