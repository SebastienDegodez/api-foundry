package io.github.qa.foundry.infrastructure.checks;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import com.sun.net.httpserver.HttpServer;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckOutcome;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.InetSocketAddress;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The reference invalid files of the checks of E1.10, one per check under
 * {@code src/test/resources/reference/delivery-checks/}: each fails its own
 * check with the finding it names, and only that check.
 */
class ParsedDeliveryChecksTest {
   private static final String DATASET = "reference/delivery-checks/";
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";
   private static final String AI_FILE = "examples/api-pastry-2.0.ai-examples.yaml";
   private static final ProposedFile VALID_EXAMPLES = new ProposedFile(EXAMPLES_FILE,
         read("valid/api-pastry-2.0.examples.yaml"));
   private static final SourceContract CONTRACT = new SourceContract("api-pastry-2.0.yaml",
         read("api-pastry-2.0.yaml"));

   private final ParsedDeliveryChecks checks = new ParsedDeliveryChecks();

   @Test
   void theGeneratedFilesOfApiPastryPassEveryCheck() {
      CheckReport report = checks.check(candidate(List.of(VALID_EXAMPLES), Optional.of(CONTRACT)));

      assertEquals(Arrays.stream(DeliveryCheck.values()).map(CheckResult::passed).toList(), report.results());
   }

   static Stream<Arguments> invalidFiles() {
      return Stream.of(
            Arguments.of("openapi-valid", List.of(VALID_EXAMPLES),
                  Optional.of(new SourceContract("api-pastry-2.0.yaml", read("openapi-valid/api-pastry-2.0.yaml"))),
                  DeliveryCheck.OPENAPI_VALID, FindingReason.OPENAPI_INVALID, "api-pastry-2.0.yaml"),
            Arguments.of("api-examples-v1alpha1",
                  List.of(new ProposedFile(EXAMPLES_FILE, read("api-examples-v1alpha1/api-pastry-2.0.examples.yaml"))),
                  Optional.of(CONTRACT), DeliveryCheck.API_EXAMPLES_VALID, FindingReason.UNKNOWN_PROPERTY,
                  EXAMPLES_FILE),
            Arguments.of("operation-keys",
                  List.of(new ProposedFile(EXAMPLES_FILE, read("operation-keys/api-pastry-2.0.examples.yaml"))),
                  Optional.of(CONTRACT), DeliveryCheck.OPERATION_KEYS_CONFORM, FindingReason.UNKNOWN_OPERATION,
                  EXAMPLES_FILE),
            Arguments.of("no-secret",
                  List.of(new ProposedFile(EXAMPLES_FILE, read("no-secret/api-pastry-2.0.examples.yaml"))),
                  Optional.of(CONTRACT), DeliveryCheck.NO_SECRET, FindingReason.SECRET_FOUND, EXAMPLES_FILE),
            Arguments.of("ai-file-flagged",
                  List.of(VALID_EXAMPLES,
                        new ProposedFile(AI_FILE, read("ai-file-flagged/api-pastry-2.0.ai-examples.yaml"))),
                  Optional.of(CONTRACT), DeliveryCheck.AI_FILE_FLAGGED, FindingReason.AI_MENTION_MISSING, AI_FILE));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("invalidFiles")
   void eachReferenceInvalidFileFailsItsOwnCheckOnly(String dataset, List<ProposedFile> files,
         Optional<SourceContract> contract, DeliveryCheck check, FindingReason reason, String path) {
      CheckReport report = checks.check(candidate(files, contract));

      assertEquals(List.of(check), report.failed().stream().map(CheckResult::check).toList(), report.toString());
      List<CheckFinding> findings = report.failed().get(0).findings();
      assertEquals(List.of(reason), findings.stream().map(CheckFinding::reason).distinct().toList(),
            findings.toString());
      assertEquals(List.of(path), findings.stream().map(CheckFinding::path).distinct().toList());
   }

   @Test
   void namesTheUnknownRootPropertyAndTheUnknownOperation() {
      CheckReport unknownProperty = checks.check(candidate(
            List.of(new ProposedFile(EXAMPLES_FILE, read("api-examples-v1alpha1/api-pastry-2.0.examples.yaml"))),
            Optional.of(CONTRACT)));
      CheckReport unknownOperation = checks.check(
            candidate(List.of(new ProposedFile(EXAMPLES_FILE, read("operation-keys/api-pastry-2.0.examples.yaml"))),
                  Optional.of(CONTRACT)));

      assertEquals(List.of(new CheckFinding(FindingReason.UNKNOWN_PROPERTY, EXAMPLES_FILE, "comment")),
            unknownProperty.failed().get(0).findings());
      assertEquals(List.of(new CheckFinding(FindingReason.UNKNOWN_OPERATION, EXAMPLES_FILE, "DELETE /pastry/{name}")),
            unknownOperation.failed().get(0).findings());
   }

   @Test
   void namesAnUnknownPropertyInsideAnExample() {
      String examples = read("valid/api-pastry-2.0.examples.yaml").replace("      request: {}\n",
            "      request: {}\n      comment: relu\n");

      CheckReport report = checks
            .check(candidate(List.of(new ProposedFile(EXAMPLES_FILE, examples)), Optional.of(CONTRACT)));

      assertEquals(List.of(DeliveryCheck.API_EXAMPLES_VALID),
            report.failed().stream().map(CheckResult::check).toList());
      assertEquals(List.of(new CheckFinding(FindingReason.UNKNOWN_PROPERTY, EXAMPLES_FILE, "comment")),
            report.failed().get(0).findings());
   }

   @Test
   void explainsAViolationInsideAnExampleByTheClosestAlternative() {
      String examples = read("valid/api-pastry-2.0.examples.yaml").replace("      request: {}\n",
            "      request: none\n");

      CheckReport report = checks
            .check(candidate(List.of(new ProposedFile(EXAMPLES_FILE, examples)), Optional.of(CONTRACT)));

      assertEquals(
            List.of(new CheckFinding(FindingReason.SCHEMA_VIOLATION, EXAMPLES_FILE,
                  "/operations/GET ~1pastry/nominal/request : string found, object expected")),
            report.failed().get(0).findings());
   }

   // The contract parsed last is reused only for that very contract: a preview
   // of several workflows parses it once, another contract is parsed afresh.
   @Test
   void candidatesCheckedTogetherGetTheReportsEachGetsAlone() {
      SourceContract invalid = new SourceContract("api-pastry-2.0.yaml", "just: text\n");
      List<DeliveryCandidate> candidates = List.of(candidate(List.of(VALID_EXAMPLES), Optional.of(CONTRACT)),
            candidate(List.of(VALID_EXAMPLES), Optional.of(CONTRACT)),
            candidate(List.of(VALID_EXAMPLES), Optional.of(invalid)),
            candidate(List.of(VALID_EXAMPLES), Optional.of(CONTRACT)),
            candidate(List.of(VALID_EXAMPLES), Optional.empty()));

      List<CheckReport> together = checks.checkEach(candidates);

      assertEquals(candidates.stream().map(checks::check).map(CheckReport::failed).toList(),
            together.stream().map(CheckReport::failed).toList());
      assertEquals(
            List.of(List.of(), List.of(), List.of(DeliveryCheck.OPENAPI_VALID, DeliveryCheck.OPERATION_KEYS_CONFORM),
                  List.of()),
            together.stream().limit(4)
                  .map(report -> report.failed().stream().map(CheckResult::check).distinct().toList()).toList());
   }

   // A contract whose $ref leaves the document is invalid, never followed.
   @Test
   void aContractWithAnExternalReferenceIsCheckedWithoutFollowingIt() throws IOException {
      AtomicInteger hits = new AtomicInteger();
      HttpServer server = HttpServer.create(new InetSocketAddress("127.0.0.1", 0), 0);
      server.createContext("/", exchange -> {
         hits.incrementAndGet();
         exchange.sendResponseHeaders(404, -1);
         exchange.close();
      });
      server.start();
      String remote = "http://127.0.0.1:" + server.getAddress().getPort() + "/x";
      try {
         CheckReport report = checks.check(candidate(List.of(VALID_EXAMPLES), Optional.of(new SourceContract(
               "api-pastry-2.0.yaml",
               "openapi: 3.0.3\ninfo: {title: t, version: '1'}\n" + "paths:\n  /x: {$ref: '" + remote + "'}\n"))));

         assertFalse(report.failed().isEmpty());
         assertEquals(0, hits.get());
      } finally {
         server.stop(0);
      }
   }

   @Test
   void aContractThatIsNoOpenApiDocumentIsInvalid() {
      CheckReport report = checks.check(
            candidate(List.of(VALID_EXAMPLES), Optional.of(new SourceContract("api-pastry-2.0.yaml", "just: text\n"))));

      assertEquals(DeliveryCheck.OPENAPI_VALID, report.failed().get(0).check());
      assertEquals(FindingReason.OPENAPI_INVALID, report.failed().get(0).findings().get(0).reason());
   }

   @Test
   void withoutContractTheContractChecksFail() {
      CheckReport report = checks.check(candidate(List.of(VALID_EXAMPLES), Optional.empty()));

      assertEquals(List.of(DeliveryCheck.OPENAPI_VALID, DeliveryCheck.OPERATION_KEYS_CONFORM),
            report.failed().stream().map(CheckResult::check).toList());
      assertEquals(List.of(FindingReason.CONTRACT_MISSING, FindingReason.CONTRACT_MISSING),
            report.failed().stream().flatMap(result -> result.findings().stream()).map(CheckFinding::reason).toList());
   }

   @Test
   void anUnreadableExamplesFileViolatesTheSchema() {
      CheckReport report = checks.check(
            candidate(List.of(new ProposedFile(EXAMPLES_FILE, "operations: [unclosed\n")), Optional.of(CONTRACT)));

      assertEquals(CheckOutcome.FAILED, report.results().get(1).outcome());
      assertEquals(FindingReason.SCHEMA_VIOLATION, report.results().get(1).findings().get(0).reason());
   }

   static Stream<Arguments> unreadableExamples() {
      return Stream.of(Arguments.of("an empty file", EXAMPLES_FILE, "", FindingReason.SCHEMA_VIOLATION),
            Arguments.of("a file that is only a word", EXAMPLES_FILE, "hello\n", FindingReason.SCHEMA_VIOLATION),
            Arguments.of("a list at the root", EXAMPLES_FILE, "- apiVersion: mocks.microcks.io/v1alpha1\n",
                  FindingReason.SCHEMA_VIOLATION),
            Arguments.of("a .yml file with an unknown root property", "examples/api-pastry-2.0.examples.yml",
                  "comment: relu\n" + read("valid/api-pastry-2.0.examples.yaml"), FindingReason.UNKNOWN_PROPERTY),
            Arguments.of("a root key written twice", EXAMPLES_FILE,
                  read("valid/api-pastry-2.0.examples.yaml") + "kind: APIExamples\n", FindingReason.SCHEMA_VIOLATION),
            Arguments.of("a file no check knows", "examples/notes.txt", "kind: APIExamples\n",
                  FindingReason.UNRECOGNISED_FILE));
   }

   /**
    * Fail closed: what the checks cannot read as an APIExamples file does not
    * leave.
    */
   @ParameterizedTest(name = "{0}")
   @MethodSource("unreadableExamples")
   void aFileTheChecksCannotReadAsApiExamplesFails(String name, String path, String content, FindingReason reason) {
      CheckReport report = checks
            .check(candidate(List.of(VALID_EXAMPLES, new ProposedFile(path, content)), Optional.of(CONTRACT)));

      assertEquals(List.of(DeliveryCheck.API_EXAMPLES_VALID), report.failed().stream().map(CheckResult::check).toList(),
            report.toString());
      assertEquals(List.of(reason),
            report.failed().get(0).findings().stream().map(CheckFinding::reason).distinct().toList(),
            report.toString());
      assertEquals(List.of(path),
            report.failed().get(0).findings().stream().map(CheckFinding::path).distinct().toList());
   }

   private static DeliveryCandidate candidate(List<ProposedFile> files, Optional<SourceContract> contract) {
      return new DeliveryCandidate(
            new DeliveryContent(new ProposedContent(
                  new ProposalSubject(ApiIdentity.of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                  new ProposedFiles(files), new CoverageReport(List.of())), new PullRequestText("title", "")),
            contract);
   }

   private static String read(String resource) {
      try {
         Path path = Path.of(ParsedDeliveryChecksTest.class.getClassLoader().getResource(DATASET + resource).toURI());
         return Files.readString(path, StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      } catch (URISyntaxException wrongPath) {
         throw new IllegalStateException(resource, wrongPath);
      }
   }
}
