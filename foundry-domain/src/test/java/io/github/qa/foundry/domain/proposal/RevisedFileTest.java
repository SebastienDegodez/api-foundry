package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.Forge;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The file a team folder change carries to its pull request, on a branch named
 * after the file and its revised text (E5.3, E1.5).
 */
class RevisedFileTest {
   private static final DocumentPath PASTRY_NAMES = new DocumentPath(".foundry/dictionaries/pastry-names.csv");

   @Test
   void carriesTheRevisedTextAtItsPath() {
      RevisedFile file = new RevisedFile(PASTRY_NAMES, new FileRevision("name\nEclair\n", "name\nEclair\nOpéra\n"));

      assertEquals(List.of(".foundry/dictionaries/pastry-names.csv"), file.files().paths());
      assertEquals(List.of("name\nEclair\nOpéra\n"), file.files().stream().map(ProposedFile::content).toList());
   }

   @Test
   void itsBranchIsTheFileStemAndTheFirstEightDigitsOfTheSha256OfTheRevisedText() {
      // SHA-256 of "a\n" is 87428fc5…
      RevisedFile file = new RevisedFile(new DocumentPath(".foundry/config.yaml"), new FileRevision("", "a\n"));

      assertEquals("foundry/config-87428fc5", file.branch().value());
   }

   @Test
   void theSameEditNamesTheSameBranchAndAnotherEditAnother() {
      FileRevision paris = new FileRevision("name\n", "name\nParis-Brest\n");

      assertEquals(new RevisedFile(PASTRY_NAMES, paris).branch(), new RevisedFile(PASTRY_NAMES, paris).branch());
      assertNotEquals(new RevisedFile(PASTRY_NAMES, paris).branch(),
            new RevisedFile(PASTRY_NAMES, new FileRevision("name\n", "name\nOpéra\n")).branch());
   }

   @Test
   void aFileNameWithoutExtensionOrWithSignsGitRefusesStillNamesABranch() {
      assertEquals("foundry/my-names-87428fc5",
            new RevisedFile(new DocumentPath("my names"), new FileRevision("", "a\n")).branch().value());
      assertEquals("foundry/iban-fr-v2-87428fc5",
            new RevisedFile(new DocumentPath(".foundry/dictionaries/iban-fr.v2.csv"), new FileRevision("", "a\n"))
                  .branch().value());
   }

   @Test
   void aRevisionThatChangesNothingIsRefused() {
      TeamFolderUnchanged refused = assertThrows(TeamFolderUnchanged.class,
            () -> new RevisedFile(PASTRY_NAMES, new FileRevision("name\n", "name\n")));

      assertEquals(PASTRY_NAMES, refused.path());
   }

   // The base must still hold the text the change was computed from
   @Test
   void itsCommitExpectsTheCurrentTextOnTheBase() {
      CommitFiles commit = new RevisedFile(PASTRY_NAMES, new FileRevision("hello\n", "hello\nParis-Brest\n")).commit();

      assertEquals(List.of(".foundry/dictionaries/pastry-names.csv"), commit.files().paths());
      assertEquals(List.of(new BaseFile(".foundry/dictionaries/pastry-names.csv",
            new BlobId("ce013625030ba8dba906f756967f9e9ca394464a"))), commit.expected());
   }

   @Test
   void itsPullRequestCarriesTheOneFileOnItsBranch() {
      RevisedFile file = new RevisedFile(PASTRY_NAMES, new FileRevision("name\n", "name\nParis-Brest\n"));
      PullRequestText text = new PullRequestText("Modifier pastry-names.csv", "Modifié dans Foundry par claire.");

      PullRequestDelivery delivery = PullRequestDelivery
            .of(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"), file, text);

      assertEquals(file.branch(), delivery.branch());
      assertEquals(file.files().paths(), delivery.files().paths());
      assertEquals(text, delivery.description());
      assertEquals(file.commit().expected(), delivery.expected());
   }
}
