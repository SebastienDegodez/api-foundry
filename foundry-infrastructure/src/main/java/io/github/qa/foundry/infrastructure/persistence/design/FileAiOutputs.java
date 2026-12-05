package io.github.qa.foundry.infrastructure.persistence.design;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.AiOutputs;
import io.github.qa.foundry.domain.design.AnsweredOperation;
import io.github.qa.foundry.domain.design.GapAnswer;
import io.github.qa.foundry.domain.design.OperationPrint;
import io.github.qa.foundry.domain.design.ValueOrigin;
import io.github.qa.foundry.domain.design.ValuePath;
import io.github.qa.foundry.domain.design.ValueRank;
import io.github.qa.foundry.domain.design.WrittenAiOutputs;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.NoSuchFileException;
import java.nio.file.Path;
import java.nio.file.StandardCopyOption;
import java.nio.file.StandardOpenOption;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;
import java.util.List;
import java.util.Comparator;
import java.util.function.UnaryOperator;
import java.util.stream.Collectors;

/**
 * The AI outputs of each team space, kept on disk so that they survive a
 * restart and every replica sharing the directory takes them again (E1.7, PRD
 * §11 Scalability): one JSON document per provider and API version in
 * {@code <directory>/<team space>/ai-outputs/<SHA-256 of provider, API and version>.json}.
 * A change reads the current document and writes the next one in a temporary
 * file of its own beside it, then moves it in place atomically, all under an
 * exclusive lock of {@code <team space>/ai-outputs.lock}: two replicas never
 * lose each other's outputs, a reader sees the former or the next document
 * whole, and a crash while writing keeps the former. A document it cannot read,
 * or one written for another provider, API or version, counts as no output,
 * with a warning: the AI is asked again and the next output replaces it. A team
 * space reads only its own documents (§11 Isolation).
 */
public final class FileAiOutputs implements AiOutputs {
   private static final System.Logger LOG = System.getLogger(FileAiOutputs.class.getName());
   private static final String OUTPUTS = "ai-outputs";
   private static final String LOCK = "ai-outputs.lock";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;

   public FileAiOutputs(Path directory) {
      this.directory = directory;
   }

   @Override
   public WrittenAiOutputs written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) {
      return read(file(teamSpaceId, provider, api), provider, api);
   }

   @Override
   public synchronized void update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api,
         UnaryOperator<WrittenAiOutputs> change) {
      Path file = file(teamSpaceId, provider, api);
      try {
         Files.createDirectories(file.getParent());
         try (FileChannel guard = FileChannel.open(directory.resolve(teamSpaceId.value()).resolve(LOCK),
               StandardOpenOption.CREATE, StandardOpenOption.WRITE); FileLock lock = guard.lock()) {
            byte[] content = JSON
                  .writeValueAsBytes(Document.of(provider, api, change.apply(read(file, provider, api))));
            Path written = Files.createTempFile(file.getParent(), file.getFileName().toString(), ".tmp");
            try {
               try (FileChannel channel = FileChannel.open(written, StandardOpenOption.WRITE,
                     StandardOpenOption.TRUNCATE_EXISTING)) {
                  ByteBuffer document = ByteBuffer.wrap(content);
                  while (document.hasRemaining()) {
                     channel.write(document);
                  }
                  channel.force(true);
               }
               Files.move(written, file, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
            } finally {
               Files.deleteIfExists(written);
            }
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot write the AI outputs " + file, e);
      }
   }

   private static WrittenAiOutputs read(Path file, AiProvider provider, ApiIdentity api) {
      try {
         Document document = JSON.readValue(new String(Files.readAllBytes(file), StandardCharsets.UTF_8),
               Document.class);
         if (!document.isFor(provider, api)) {
            LOG.log(System.Logger.Level.WARNING,
                  "Ignored the AI outputs {0}, written for another provider, API or version", file);
            return WrittenAiOutputs.none();
         }
         return document.outputs();
      } catch (NoSuchFileException none) {
         return WrittenAiOutputs.none();
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Ignored the unreadable AI outputs {0}: {1}", file,
               unreadable.getClass().getSimpleName());
         return WrittenAiOutputs.none();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the AI outputs " + file, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api) {
      return directory.resolve(teamSpaceId.value()).resolve(OUTPUTS).resolve(
            sha256(provider.identifier() + '\n' + api.name().value() + '\n' + api.version().value()) + ".json");
   }

   private static String sha256(String text) {
      try {
         return HexFormat.of()
               .formatHex(MessageDigest.getInstance("SHA-256").digest(text.getBytes(StandardCharsets.UTF_8)));
      } catch (NoSuchAlgorithmException e) {
         throw new IllegalStateException("SHA-256 is part of every Java runtime", e);
      }
   }

   /**
    * The AI outputs of one provider for one API version, as a file. Additions
    * only.
    */
   record Document(String provider, String api, String version, List<Operation> operations) {
      static Document of(AiProvider provider, ApiIdentity api, WrittenAiOutputs outputs) {
         return new Document(provider.identifier(), api.name().value(), api.version().value(),
               outputs.operations().stream().map(Operation::of).toList());
      }

      boolean isFor(AiProvider asked, ApiIdentity named) {
         return asked.identifier().equals(provider) && named.name().value().equals(api)
               && named.version().value().equals(version);
      }

      WrittenAiOutputs outputs() {
         return new WrittenAiOutputs(operations.stream().map(Operation::answered).toList());
      }
   }

   /**
    * What the AI answered about one operation, and the print of what it was asked.
    */
   record Operation(String operation, String digest, List<Answer> answers) {
      static Operation of(AnsweredOperation answered) {
         return new Operation(answered.print().operation().value(), answered.print().digest(),
               answered
                     .answers().entrySet().stream().map(entry -> new Answer(entry.getKey().text(),
                           entry.getValue().json(), entry.getValue().origin().source()))
                     .sorted(Comparator.comparing(Answer::path)).toList());
      }

      AnsweredOperation answered() {
         return new AnsweredOperation(new OperationPrint(new OperationKey(operation), digest), answers.stream().collect(
               Collectors.toMap(answer -> new ValuePath(answer.path()), Answer::answer, (former, later) -> later)));
      }
   }

   /** The AI's answer for one gap, and its origin. */
   record Answer(String path, String json, String origin) {
      GapAnswer answer() {
         return new GapAnswer(json, new ValueOrigin(ValueRank.AI, origin));
      }
   }
}
