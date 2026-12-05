package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The checks of E1.10 the domain owns, on the files' text (no secret, AI file
 * flagged), and what a check report means: a result per check in catalogue
 * order, flags that do not block, failures that do.
 */
class DeliveryChecksTest {
   private static final String EXAMPLES = "examples/api-pastry-2.0.examples.yaml";
   private static final String AI_EXAMPLES = "examples/api-pastry-2.0.ai-examples.yaml";

   static Stream<Arguments> secrets() {
      return Stream.of(Arguments.of("-----BEGIN RSA PRIVATE KEY-----\nMIIE\n", "private-key"),
            Arguments.of("-----BEGIN PRIVATE KEY-----\n", "private-key"),
            Arguments.of("token: ghp_" + "a".repeat(36), "github-token"),
            Arguments.of("token: gho_" + "B1".repeat(18), "github-token"),
            Arguments.of("x-api-key: AKIAIOSFODNN7EXAMPLE", "aws-access-key"),
            Arguments.of("x-api-key: ASIAIOSFODNN7EXAMPLE", "aws-access-key"),
            Arguments.of("hook: xoxb-1234567890-abc", "slack-token"),
            Arguments.of("token: github_pat_11ABCDEFG0123456789_abcdefghijklmnopqrstuvwxyz", "github-token"),
            Arguments.of("token: eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJjbGFpcmUifQ.c2lnbmF0dXJlLXZhbHVl", "json-web-token"),
            Arguments.of("key: sk_" + "live_4eC39HqLyjWDarjtT1zdp7dc", "stripe-key"),
            Arguments.of("key: rk_" + "live_4eC39HqLyjWDarjtT1zdp7dc", "stripe-key"),
            Arguments.of("key: AIzaSyA1b2C3d4E5f6G7h8I9j0K1l2M3n4O5p6Q", "google-api-key"));
   }

   @Test
   void aRealTokenInAnAuthorizationHeaderStillFails() {
      CheckResult noSecret = ContentChecks.of(delivered(new ProposedFile(EXAMPLES,
            "Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJjbGFpcmUifQ.c2lnbmF0dXJlLXZhbHVl"))).get(0);

      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, EXAMPLES, "json-web-token"),
            new CheckFinding(FindingReason.SECRET_SUSPECTED, EXAMPLES, "authorization")), noSecret.findings());
      assertEquals(CheckOutcome.FAILED, noSecret.outcome());
   }

   /**
    * Values a login API legitimately shows in its examples: a password, an
    * {@code Authorization} header, a client secret, an API key. They could be
    * real, so a person looks at them, but they never block the delivery.
    */
   static Stream<Arguments> credentialsInExamples() {
      return Stream.of(Arguments.of("password: aaaaaaaa", "password"),
            Arguments.of("{\"login\":\"claire\",\"password\":\"P@ssw0rd!\"}", "password"),
            Arguments.of("\"password\": \"S3cr3t!Pa55\"", "password"), Arguments.of("user_pwd: hunter2", "password"),
            Arguments.of("newPassword: hunter2", "password"), Arguments.of("db.password=hunter2", "password"),
            Arguments.of("OAUTH_CLIENT_SECRET: " + "9f86d081884c7d659a2feaa0c55ad015", "client-secret"),
            Arguments.of("Authorization: Bearer abc123", "authorization"),
            Arguments.of("headers:\n  Authorization: Basic Y2xhaXJlOnMzY3IzdA==", "authorization"),
            Arguments.of("client_secret: " + "9f86d081884c7d659a2feaa0c55ad015", "client-secret"),
            Arguments.of("x-api-key: " + "a3f1c2e4b5d6978812345678abcdef90", "api-key"));
   }

   @ParameterizedTest(name = "{1}")
   @MethodSource("credentialsInExamples")
   void aCredentialInAnExamplesFileIsFlaggedWithoutBlocking(String text, String kind) {
      CheckResult noSecret = ContentChecks.of(delivered(new ProposedFile(EXAMPLES, text))).get(0);

      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_SUSPECTED, EXAMPLES, kind)), noSecret.findings());
      assertEquals(CheckOutcome.FLAGGED, noSecret.outcome());
   }

   @ParameterizedTest(name = "{1}")
   @MethodSource("credentialsInExamples")
   void aCredentialInThePullRequestTextFails(String text, String kind) {
      CheckResult noSecret = ContentChecks
            .of(new DeliveryContent(content(), new PullRequestText("foundry: examples", text))).get(0);

      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, "pull-request/body", kind)),
            noSecret.findings());
      assertEquals(CheckOutcome.FAILED, noSecret.outcome());
   }

   @Test
   void aClientSecretOrApiKeyThatIsNoLongHexValueIsNoFinding() {
      CheckResult noSecret = ContentChecks
            .of(delivered(new ProposedFile(EXAMPLES, "client_secret: my-client\nx-api-key: 1234"))).get(0);

      assertEquals(List.of(), noSecret.findings());
   }

   @ParameterizedTest(name = "{1}")
   @MethodSource("secrets")
   void findsEachKindOfSecret(String text, String kind) {
      CheckResult noSecret = ContentChecks.of(delivered(new ProposedFile(EXAMPLES, text))).get(0);

      assertEquals(DeliveryCheck.NO_SECRET, noSecret.check());
      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, EXAMPLES, kind)), noSecret.findings());
      assertEquals(CheckOutcome.FAILED, noSecret.outcome());
   }

   static Stream<String> lookAlikes() {
      return Stream.of("-----BEGIN PUBLIC KEY-----", "ghp_" + "a".repeat(35), "token: xghp_" + "a".repeat(36),
            "AKIAIOSFODNN7EXAMPL", "AKIAIOSFODNN7EXAMPLEX", "akiaiosfodnn7example", "xoxb-123456789",
            "name: Millefeuille", "password: <your-password>", "password: ${PASSWORD}", "password: '{{password}}'",
            "password: \"********\"", "password:", "password:\n  type: string", "authorization:\n  description: who",
            "Authorization: Bearer {{token}}", "Authorization: <token>", "Authorization: Bearer ${TOKEN}",
            "sk_" + "test_4eC39HqLyjWDarjtT1zdp7dc", "eyJhbGciOiJIUzI1NiJ9", "\"requirePassword\": true",
            "showPassword: false", "mustChangePwd=TRUE", "resetPassword: null");
   }

   @ParameterizedTest
   @MethodSource("lookAlikes")
   void aTextThatOnlyLooksLikeASecretPasses(String text) {
      CheckResult noSecret = ContentChecks.of(delivered(new ProposedFile(EXAMPLES, text))).get(0);

      assertEquals(List.of(), noSecret.findings());
      assertEquals(CheckOutcome.PASSED, noSecret.outcome());
   }

   @Test
   void namesEverySecretOfEveryFile() {
      List<CheckFinding> findings = ContentChecks.of(delivered(new ProposedFile(EXAMPLES, "AKIAIOSFODNN7EXAMPLE"),
            new ProposedFile(AI_EXAMPLES, "-----BEGIN EC PRIVATE KEY----- xoxp-1234567890"))).get(0).findings();

      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, EXAMPLES, "aws-access-key"),
            new CheckFinding(FindingReason.SECRET_FOUND, AI_EXAMPLES, "private-key"),
            new CheckFinding(FindingReason.SECRET_FOUND, AI_EXAMPLES, "slack-token")), findings);
   }

   @Test
   void flagsAnAiFileThatCarriesItsMentionWithoutFailing() {
      CheckResult aiFile = ContentChecks.of(delivered(new ProposedFile(EXAMPLES, "kind: APIExamples"),
            new ProposedFile(AI_EXAMPLES, "# Generated by AI, review needed\nkind: APIExamples"))).get(1);

      assertEquals(DeliveryCheck.AI_FILE_FLAGGED, aiFile.check());
      assertEquals(List.of(new CheckFinding(FindingReason.AI_FILE, AI_EXAMPLES, "")), aiFile.findings());
      assertEquals(CheckOutcome.FLAGGED, aiFile.outcome());
   }

   @Test
   void failsAnAiFileWhoseMentionIsNotInItsHeader() {
      CheckResult aiFile = ContentChecks.of(delivered(
            new ProposedFile(AI_EXAMPLES, "kind: APIExamples\nmetadata:\n  name: Generated by AI, review needed\n")))
            .get(1);

      assertEquals(CheckOutcome.FAILED, aiFile.outcome());
   }

   @Test
   void flagsAnAiFileWrittenAsYml() {
      CheckResult aiFile = ContentChecks
            .of(delivered(new ProposedFile("examples/api-pastry-2.0.ai-examples.yml", "kind: APIExamples"))).get(1);

      assertEquals(CheckOutcome.FAILED, aiFile.outcome());
   }

   @Test
   void failsAnAiFileWithoutItsMention() {
      CheckResult aiFile = ContentChecks
            .of(delivered(new ProposedFile(AI_EXAMPLES, "# Generated by AI\nkind: APIExamples"))).get(1);

      assertEquals(
            List.of(new CheckFinding(FindingReason.AI_MENTION_MISSING, AI_EXAMPLES, "Generated by AI, review needed")),
            aiFile.findings());
      assertEquals(CheckOutcome.FAILED, aiFile.outcome());
   }

   @Test
   void aFileWrittenByAnAlgorithmIsNoAiFile() {
      CheckResult aiFile = ContentChecks.of(delivered(new ProposedFile(EXAMPLES, "kind: APIExamples"))).get(1);

      assertEquals(CheckOutcome.PASSED, aiFile.outcome());
   }

   @Test
   void aCandidateReportsTheFormatResultsThenItsOwnChecks() {
      DeliveryCandidate candidate = new DeliveryCandidate(delivered(new ProposedFile(EXAMPLES, "AKIAIOSFODNN7EXAMPLE")),
            Optional.empty());
      CheckResult openApi = new CheckResult(DeliveryCheck.OPENAPI_VALID,
            List.of(new CheckFinding(FindingReason.CONTRACT_MISSING, "", "")));

      CheckReport report = candidate.report(List.of(openApi, CheckResult.passed(DeliveryCheck.API_EXAMPLES_VALID),
            CheckResult.passed(DeliveryCheck.OPERATION_KEYS_CONFORM), CheckResult.passed(DeliveryCheck.ARAZZO_VALID)));

      assertEquals(List.of(DeliveryCheck.OPENAPI_VALID, DeliveryCheck.NO_SECRET),
            report.failed().stream().map(CheckResult::check).toList());
      assertFalse(report.deliverable());
      assertEquals(candidate.proposed().files(), candidate.files());
   }

   @Test
   void aReportNamesEveryCheckOnceInCatalogueOrder() {
      List<CheckResult> passed = Arrays.stream(DeliveryCheck.values()).map(CheckResult::passed).toList();
      List<CheckResult> reversed = new ArrayList<>(passed);
      java.util.Collections.reverse(reversed);

      DeliveryCandidate candidate = candidate();

      assertThrows(IllegalArgumentException.class,
            () -> new CheckReport(candidate, new CheckResults(passed.subList(0, 4))));
      assertThrows(IllegalArgumentException.class, () -> new CheckReport(candidate, new CheckResults(reversed)));
      assertTrue(new CheckReport(candidate, new CheckResults(passed)).deliverable());
      assertEquals(List.of(), new CheckReport(candidate, new CheckResults(passed)).failed());
   }

   @Test
   void aFlagDoesNotBlockTheDelivery() {
      DeliveryCandidate candidate = candidate();
      CheckReport report = report(candidate, new CheckResult(DeliveryCheck.AI_FILE_FLAGGED,
            List.of(new CheckFinding(FindingReason.AI_FILE, AI_EXAMPLES, ""))));

      assertTrue(report.deliverable());
      report.requireDeliverable(candidate);
   }

   @Test
   void aFailedCheckBlocksTheDeliveryAndIsNamed() {
      CheckResult unknownProperty = new CheckResult(DeliveryCheck.API_EXAMPLES_VALID,
            List.of(new CheckFinding(FindingReason.AI_FILE, EXAMPLES, ""),
                  new CheckFinding(FindingReason.UNKNOWN_PROPERTY, EXAMPLES, "comment")));

      DeliveryCandidate candidate = candidate();

      DeliveryBlocked blocked = assertThrows(DeliveryBlocked.class,
            () -> report(candidate, unknownProperty).requireDeliverable(candidate));

      assertEquals(List.of(unknownProperty), blocked.failed());
      assertEquals(CheckOutcome.FAILED, unknownProperty.outcome());
   }

   @Test
   void aReportAnswersOnlyForTheCandidateItWasMadeFrom() {
      CheckReport report = report(candidate(), CheckResult.passed(DeliveryCheck.NO_SECRET));
      DeliveryCandidate other = candidate();

      assertThrows(IllegalArgumentException.class, () -> report.requireDeliverable(other));
   }

   @Test
   void findsASecretInThePullRequestText() {
      List<CheckFinding> findings = ContentChecks
            .of(new DeliveryContent(content(),
                  new PullRequestText("token ghp_" + "a".repeat(36), "Authorization: Bearer 4f9c2a7e1b8d4c3f")))
            .get(0).findings();

      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, "pull-request/title", "github-token"),
            new CheckFinding(FindingReason.SECRET_FOUND, "pull-request/body", "authorization")), findings);
   }

   @Test
   void aPullRequestTextStaysWithinGitHubsLimits() {
      assertEquals("t".repeat(256), new PullRequestTitle("t".repeat(256)).value());
      assertEquals("b".repeat(65_536), new PullRequestBody("b".repeat(65_536)).value());
      assertEquals(256,
            assertThrows(PullRequestTitleInvalid.class, () -> new PullRequestTitle("t".repeat(257))).limit());
      assertThrows(PullRequestTitleInvalid.class, () -> new PullRequestTitle("one\ntwo"));
      assertThrows(PullRequestTitleInvalid.class, () -> new PullRequestTitle("one\rtwo"));
      assertEquals(65_536,
            assertThrows(PullRequestBodyTooLong.class, () -> new PullRequestBody("b".repeat(65_537))).limit());
   }

   @Test
   void readsASeverityByItsName() {
      assertEquals(Severity.BREAKING, Severity.named("breaking"));
      assertEquals(Severity.COMPATIBLE, Severity.named("compatible"));
      assertThrows(IllegalArgumentException.class, () -> Severity.named("BREAKING"));
      assertThrows(IllegalArgumentException.class, () -> Severity.named("minor"));
   }

   @Test
   void aPullRequestTextHasATitleAndAnEmptyBodyByDefault() {
      assertEquals("", new PullRequestText("foundry: examples", null).body().value());
      assertEquals("body", new PullRequestText("foundry: examples", "body").body().value());
      assertThrows(PullRequestTitleMissing.class, () -> new PullRequestText(null, "body"));
      assertThrows(PullRequestTitleMissing.class, () -> new PullRequestText("  ", "body"));
   }

   @Test
   void aContractFoundryWroteIsReadWholeForSecretsAContractAPersonWroteIsNot() {
      SourceContract contract = new SourceContract("orders-svc.openapi.yaml",
            "paths:\n  /orders:\n    get:\n      parameters:\n      - name: AKIAIOSFODNN7EXAMPLE\n");
      DeliveryCandidate candidate = new DeliveryCandidate(delivered(), Optional.of(contract));
      CheckReport report = report(candidate, CheckResult.passed(DeliveryCheck.NO_SECRET));

      assertEquals(List.of(new CheckFinding(FindingReason.SECRET_FOUND, "orders-svc.openapi.yaml", "aws-access-key")),
            report.readingItsContract().results().get(DeliveryCheck.NO_SECRET.ordinal()).findings());
      assertEquals(List.of(), report.results().get(DeliveryCheck.NO_SECRET.ordinal()).findings());
      assertEquals(true, report.deliverable());
      assertEquals(false, report.readingItsContract().deliverable());
      assertEquals(List.of(),
            report(new DeliveryCandidate(delivered(), Optional.empty()), CheckResult.passed(DeliveryCheck.NO_SECRET))
                  .readingItsContract().failed());
   }

   @Test
   void aContractFoundryWroteLeavesOnlyOnceNoCheckFailedOnItsWholeText() {
      DeliveryContent content = delivered();
      DeliveryCandidate clean = new DeliveryCandidate(content,
            Optional.of(new SourceContract("a.openapi.yaml", "openapi: 3.1.0\n")));
      DeliveryCandidate keyed = new DeliveryCandidate(content,
            Optional.of(new SourceContract("a.openapi.yaml", "x: AKIAIOSFODNN7EXAMPLE\n")));
      DeliveryChecks passing = candidate -> report(candidate, CheckResult.passed(DeliveryCheck.NO_SECRET));

      assertEquals(content, clean.checkedWholeWith(passing));
      assertEquals(content, keyed.checkedWith(passing));
      assertThrows(DeliveryBlocked.class, () -> keyed.checkedWholeWith(passing));
   }

   @Test
   void candidatesCheckedTogetherAreEachCheckedInOrder() {
      DeliveryCandidate first = candidate();
      DeliveryCandidate second = candidate();
      List<DeliveryCandidate> checked = new ArrayList<>();
      DeliveryChecks recording = candidate -> {
         checked.add(candidate);
         return report(candidate, CheckResult.passed(DeliveryCheck.NO_SECRET));
      };

      List<CheckReport> reports = recording.checkEach(List.of(first, second));

      assertEquals(List.of(first, second), checked);
      assertEquals(2, reports.size());
      assertTrue(reports.stream().allMatch(CheckReport::deliverable));
      assertEquals(List.of(), recording.checkEach(List.of()));
   }

   /** A report of that candidate whose every check passed but the one given. */
   private static CheckReport report(DeliveryCandidate candidate, CheckResult result) {
      return new CheckReport(candidate, new CheckResults(Arrays.stream(DeliveryCheck.values())
            .map(check -> check == result.check() ? result : CheckResult.passed(check)).toList()));
   }

   private static DeliveryCandidate candidate() {
      return new DeliveryCandidate(delivered(), Optional.empty());
   }

   private static DeliveryContent delivered(ProposedFile... files) {
      return new DeliveryContent(content(files), new PullRequestText("foundry: examples", ""));
   }

   private static ProposedFiles files(ProposedFile... files) {
      return new ProposedFiles(List.of(files));
   }

   private static ProposedContent content(ProposedFile... files) {
      return new ProposedContent(
            new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")), files(files),
            new CoverageReport(List.of()));
   }
}
