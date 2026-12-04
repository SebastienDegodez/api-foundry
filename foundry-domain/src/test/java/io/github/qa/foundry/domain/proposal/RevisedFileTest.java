package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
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

   // The no-secret check of E1.10 on every team folder change: the file and
   // the pull request text
   @Test
   void aSecretInTheFileOrInThePullRequestTextBlocksTheChange() {
      RevisedFile token = memory("customer.id:\n  - CUS-10001\n  - ghp_" + "a".repeat(36) + "\n");
      RevisedFile clean = memory("customer.id:\n  - CUS-10001\n  - CUS-20931\n");
      PullRequestText plain = new PullRequestText("Modifier .foundry/memory/customers.yaml", "Modifié dans Foundry");

      DeliveryBlocked inFile = assertThrows(DeliveryBlocked.class, () -> token.requireNoSecret(plain));
      assertThrows(DeliveryBlocked.class, () -> clean.requireNoSecret(
            new PullRequestText("Modifier .foundry/memory/customers.yaml", "token AKIAABCDEFGHIJKLMNOP")));
      assertEquals(List.of(DeliveryCheck.NO_SECRET), inFile.failed().stream().map(CheckResult::check).toList());
      assertDoesNotThrow(() -> clean.requireNoSecret(plain));
   }

   // A credential under its key in a list, or in a flow list, is read beside
   // its key, so it is blocked as on one line
   @Test
   void aCredentialListedUnderItsKeyIsBlocked() {
      PullRequestText plain = new PullRequestText("Modifier .foundry/memory/customers.yaml", "Modifié dans Foundry");

      assertThrows(DeliveryBlocked.class, () -> memory("user.pwd:\n  - hunter2\n").requireNoSecret(plain));
      assertThrows(DeliveryBlocked.class,
            () -> memory("# old\nuser.password: [hunter2, other]\n").requireNoSecret(plain));
      assertThrows(DeliveryBlocked.class, () -> memory("authorization:\n- Bearer abc\n").requireNoSecret(plain));
      assertDoesNotThrow(() -> memory("user.pwd:\n  - <password>\n").requireNoSecret(plain));
      assertDoesNotThrow(() -> memory("customer.id: [CUS-1, CUS-2]\n").requireNoSecret(plain));
   }

   private static RevisedFile memory(String revised) {
      return new RevisedFile(new DocumentPath(".foundry/memory/customers.yaml"),
            new FileRevision("customer.id:\n  - CUS-10001\n", revised));
   }
}
