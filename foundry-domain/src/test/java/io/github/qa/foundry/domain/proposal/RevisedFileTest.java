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
   private static final DocumentPath TEST_LOGINS = new DocumentPath(".foundry/dictionaries/test-logins.yaml");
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

      DeliveryBlocked inFile = assertThrows(DeliveryBlocked.class, () -> token.secretCheck(plain));
      assertThrows(DeliveryBlocked.class, () -> clean
            .secretCheck(new PullRequestText("Modifier .foundry/memory/customers.yaml", "token AKIAABCDEFGHIJKLMNOP")));
      assertEquals(List.of(DeliveryCheck.NO_SECRET), inFile.failed().stream().map(CheckResult::check).toList());
      assertEquals(CheckOutcome.PASSED, clean.secretCheck(plain).outcome());
   }

   // A credential under its key in a list, or in a flow list, is read beside
   // its key, so it is blocked as on one line
   @Test
   void aCredentialListedUnderItsKeyIsBlocked() {
      PullRequestText plain = new PullRequestText("Modifier .foundry/memory/customers.yaml", "Modifié dans Foundry");

      assertThrows(DeliveryBlocked.class, () -> memory("user.pwd:\n  - hunter2\n").secretCheck(plain));
      assertThrows(DeliveryBlocked.class, () -> memory("# old\nuser.password: [hunter2, other]\n").secretCheck(plain));
      assertThrows(DeliveryBlocked.class, () -> memory("authorization:\n- Bearer abc\n").secretCheck(plain));
      assertEquals(CheckOutcome.PASSED, memory("user.pwd:\n  - <password>\n").secretCheck(plain).outcome());
      assertEquals(CheckOutcome.PASSED, memory("customer.id: [CUS-1, CUS-2]\n").secretCheck(plain).outcome());
   }

   // A team dictionary is the team's own test data: a credential there (a test
   // password, an Authorization header) is only flagged, so the change still
   // leaves; a key or token recognised by its shape still blocks it
   @Test
   void aCredentialInATeamDictionaryIsOnlyFlagged() {
      PullRequestText plain = new PullRequestText("Modifier .foundry/dictionaries/test-logins.yaml",
            "Modifié dans Foundry");

      CheckResult flow = dictionary("user.password: [Test1234!]\n").secretCheck(plain);
      CheckResult listed = dictionary("user.password:\n  - <password>\n  - Test1234!\n").secretCheck(plain);
      CheckResult header = dictionary("authorization:\n  - Bearer abc\n").secretCheck(plain);

      assertEquals(CheckOutcome.FLAGGED, flow.outcome());
      assertEquals(DeliveryCheck.NO_SECRET, flow.check());
      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_SUSPECTED, TEST_LOGINS.value(), "password")),
            flow.findings());
      assertEquals(flow.findings(), listed.findings());
      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_SUSPECTED, TEST_LOGINS.value(), "authorization")),
            header.findings());
      assertEquals(CheckOutcome.PASSED,
            dictionary("user.password:\n  - <password>\n  - ${PASSWORD}\n").secretCheck(plain).outcome());
   }

   @Test
   void aTokenInATeamDictionaryOrACredentialInItsPullRequestTextStillBlocksTheChange() {
      PullRequestText plain = new PullRequestText("Modifier .foundry/dictionaries/test-logins.yaml",
            "Modifié dans Foundry");
      RevisedFile token = dictionary("deploy.key:\n  - ghp_" + "a".repeat(36) + "\n");

      DeliveryBlocked blocked = assertThrows(DeliveryBlocked.class, () -> token.secretCheck(plain));
      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, TEST_LOGINS.value(), "github-token")),
            blocked.failed().get(0).findings());
      assertThrows(DeliveryBlocked.class, () -> dictionary("user.password: [Test1234!]\n")
            .secretCheck(new PullRequestText("Modifier", "password: Test1234!")));
   }

   // Only the dictionaries folder: a file merely named like it elsewhere, the
   // memory or the team configuration, stays blocked
   @Test
   void aCredentialOutsideTheDictionariesFolderIsBlocked() {
      PullRequestText plain = new PullRequestText("Modifier", "Modifié dans Foundry");

      assertThrows(DeliveryBlocked.class, () -> new RevisedFile(new DocumentPath("dictionaries/test-logins.yaml"),
            new FileRevision("", "user.password: [Test1234!]\n")).secretCheck(plain));
      assertThrows(DeliveryBlocked.class,
            () -> new RevisedFile(new DocumentPath("other/.foundry/dictionaries/test-logins.yaml"),
                  new FileRevision("", "user.password: [Test1234!]\n")).secretCheck(plain));
      assertThrows(DeliveryBlocked.class, () -> new RevisedFile(new DocumentPath(".foundry/config.yaml"),
            new FileRevision("", "password: Test1234!\n")).secretCheck(plain));
   }

   private static RevisedFile dictionary(String revised) {
      return new RevisedFile(TEST_LOGINS, new FileRevision("user.password:\n  - <password>\n", revised));
   }

   private static RevisedFile memory(String revised) {
      return new RevisedFile(new DocumentPath(".foundry/memory/customers.yaml"),
            new FileRevision("customer.id:\n  - CUS-10001\n", revised));
   }
}
