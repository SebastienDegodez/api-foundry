package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The file a team folder change carries to its pull request, on a branch named
 * after the file and its revised text (E5.3, E1.5).
 */
class RevisedFileTest {
   private static final DocumentPath PASTRY_NAMES = new DocumentPath(".foundry/dictionaries/pastry-names.csv");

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

}
