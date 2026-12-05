package io.github.qa.foundry.infrastructure.persistence.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.design.AnsweredOperation;
import io.github.qa.foundry.domain.design.GapAnswer;
import io.github.qa.foundry.domain.design.OperationPrint;
import io.github.qa.foundry.domain.design.ValueOrigin;
import io.github.qa.foundry.domain.design.ValuePath;
import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The AI outputs on disk (E1.7, §11 Scalability, §11 Isolation): kept per team
 * space, provider and API, read again after a restart or by another replica
 * sharing the directory, replaced whole, and an unreadable document counted as
 * no output.
 */
class FileAiOutputsTest {
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final AiProvider COPILOT = new AiProvider("copilot-cli");
   private static final AiProvider OPENAI = new AiProvider("openai");
   private static final ApiIdentity CLAIMS_API = ApiIdentity.of("Claims API", "0.9");
   private static final ValueOrigin ORIGIN = ValueOrigin.suggestedBy(COPILOT, "gpt-4.1", "claims-tone@abc1234");
   private static final OperationPrint DECLARE = new OperationPrint(new OperationKey("POST /claims"), "a".repeat(64));
   private static final WrittenAiOutputs OUTPUTS = new WrittenAiOutputs(List.of(
         new AnsweredOperation(DECLARE, Map.of(new ValuePath("request.body.amount"), new GapAnswer("120.00", ORIGIN),
               new ValuePath("request.body.motif"), new GapAnswer("\"Grêle\"", ORIGIN)))));

   @TempDir
   Path directory;

   @Test
   void anotherReplicaReadsTheOutputsWritten() {
      new FileAiOutputs(directory).update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);

      WrittenAiOutputs read = new FileAiOutputs(directory).written(CLAIMS, COPILOT, CLAIMS_API);

      assertEquals(1, read.operations().size());
      assertEquals(DECLARE, read.operations().get(0).print());
      assertEquals(OUTPUTS.operations().get(0).answers(), read.operations().get(0).answers());
   }

   @Test
   void aChangeStartsFromWhatAnotherReplicaWroteMeanwhile() {
      new FileAiOutputs(directory).update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);
      List<WrittenAiOutputs> seen = new java.util.ArrayList<>();

      new FileAiOutputs(directory).update(CLAIMS, COPILOT, CLAIMS_API, current -> {
         seen.add(current);
         return current;
      });

      assertEquals(List.of(DECLARE), seen.get(0).operations().stream().map(AnsweredOperation::print).toList());
   }

   @Test
   void eachTeamSpaceProviderApiAndVersionKeepsItsOwnOutputs() {
      FileAiOutputs outputs = new FileAiOutputs(directory);
      outputs.update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);

      assertEquals(List.of(), outputs.written(PAYMENTS, COPILOT, CLAIMS_API).operations());
      assertEquals(List.of(), outputs.written(CLAIMS, OPENAI, CLAIMS_API).operations());
      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, ApiIdentity.of("Order API", "0.9")).operations());
      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, ApiIdentity.of("Claims API", "1.0")).operations());
   }

   @Test
   void theNextOutputsReplaceTheFormerAndLeaveNoTemporaryFile() throws IOException {
      FileAiOutputs outputs = new FileAiOutputs(directory);
      outputs.update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);

      outputs.update(CLAIMS, COPILOT, CLAIMS_API, current -> WrittenAiOutputs.none());

      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, CLAIMS_API).operations());
      try (Stream<Path> files = Files.list(directory.resolve("claims-team").resolve("ai-outputs"))) {
         assertTrue(files.allMatch(file -> file.getFileName().toString().endsWith(".json")));
      }
   }

   @Test
   void anUnreadableDocumentCountsAsNoOutput() throws IOException {
      FileAiOutputs outputs = new FileAiOutputs(directory);
      outputs.update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);
      Path written;
      try (Stream<Path> files = Files.list(directory.resolve("claims-team").resolve("ai-outputs"))) {
         written = files.findFirst().orElseThrow();
      }

      Files.writeString(written, "{torn", StandardCharsets.UTF_8);
      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, CLAIMS_API).operations());

      Files.writeString(written,
            "{\"provider\":\"copilot-cli\",\"api\":\"Claims API\",\"operations\":"
                  + "[{\"operation\":\"POST /claims\",\"digest\":\"not a digest\",\"answers\":[]}]}",
            StandardCharsets.UTF_8);
      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, CLAIMS_API).operations());
   }

   @Test
   void aDocumentWrittenForAnotherApiCountsAsNoOutput() throws IOException {
      FileAiOutputs outputs = new FileAiOutputs(directory);
      outputs.update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);
      Path written;
      try (Stream<Path> files = Files.list(directory.resolve("claims-team").resolve("ai-outputs"))) {
         written = files.findFirst().orElseThrow();
      }

      Files.writeString(written, Files.readString(written).replace("Claims API", "Order API"));

      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, CLAIMS_API).operations());
   }

   @Test
   void aDocumentWrittenForAnotherVersionCountsAsNoOutput() throws IOException {
      FileAiOutputs outputs = new FileAiOutputs(directory);
      outputs.update(CLAIMS, COPILOT, CLAIMS_API, current -> OUTPUTS);
      Path written;
      try (Stream<Path> files = Files.list(directory.resolve("claims-team").resolve("ai-outputs"))) {
         written = files.findFirst().orElseThrow();
      }

      Files.writeString(written, Files.readString(written).replace("\"version\":\"0.9\"", "\"version\":\"1.0\""));

      assertEquals(List.of(), outputs.written(CLAIMS, COPILOT, CLAIMS_API).operations());
   }
}
