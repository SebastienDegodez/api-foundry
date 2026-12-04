package io.github.qa.foundry.infrastructure.ai;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;
import java.util.logging.Logger;
import java.util.regex.Pattern;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * GitHub Copilot CLI as the AI engine of the instance (E4.5, PRD §18): enabled
 * when the instance names its executable and model; it answers only for the
 * provider {@code copilot-cli}. Each question runs the executable once as a
 * subprocess, from an argument list and never through a shell: the prompt is
 * one argument {@code --prompt=…}, with {@code -s} (only the answer),
 * {@code --model=…} and its shell and write tools denied; in an empty working
 * folder, deleted afterwards, its standard input closed and its errors
 * discarded. Its output is read up to {@value #LONGEST_OUTPUT} bytes and its
 * run bounded by the timeout: beyond either, the process is killed and nothing
 * is answered, as for an exit code other than 0 or an output without one JSON
 * object. The prompt holds the gaps only (operation, path, field name and
 * schema), never a value; neither the prompt nor the output is logged, and its
 * token stays in its environment ({@code COPILOT_GITHUB_TOKEN}).
 */
public final class CopilotCliEngine implements AiEngine {
   static final AiProvider PROVIDER = new AiProvider("copilot-cli");
   static final int LONGEST_OUTPUT = 64 * 1024;
   static final int LONGEST_PROMPT = 32 * 1024;
   private static final Pattern MODEL = Pattern.compile("[A-Za-z0-9][A-Za-z0-9._:-]{0,63}");
   private static final Logger LOG = Logger.getLogger(CopilotCliEngine.class.getName());
   private static final ObjectMapper JSON = new ObjectMapper().enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .setNodeFactory(JsonNodeFactory.withExactBigDecimals(true));
   private static final String INSTRUCTIONS = """
         You fill example values of an API contract for test mocks. Answer with one JSON object and nothing else: \
         each key is the number of a field listed below, each value a realistic, fictitious JSON number, string or \
         boolean that the field's schema accepts. Leave out a field you cannot fill. Never write a real person's \
         data, a secret, a key or a password. The fields:
         """;

   private final Optional<Path> command;
   private final Settings settings;

   /**
    * The engine of this executable and model; enabled only when both are given and
    * the model is a model name. A relative executable is resolved from the current
    * folder, not from the empty folder it runs in.
    */
   public CopilotCliEngine(Path command, String model, Duration timeout) {
      this.command = Optional.ofNullable(command).filter(path -> model != null && MODEL.matcher(model).matches())
            .map(Path::toAbsolutePath);
      this.settings = new Settings(Optional.ofNullable(model).orElse(""), timeout);
   }

   @Override
   public List<EnabledEngine> enabled() {
      return command.map(path -> List.of(new EnabledEngine(PROVIDER, settings.model()))).orElse(List.of());
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      return command.filter(path -> PROVIDER.equals(question.provider())).flatMap(path -> run(path, question));
   }

   private Optional<AiAnswer> run(Path executable, AiQuestion question) {
      Path folder = emptyFolder();
      try {
         return output(executable, folder, prompt(question.fields())).flatMap(CopilotCliEngine::jsonObject)
               .map(answer -> new AiAnswer(settings.model(), values(answer, question.fields().size())));
      } finally {
         delete(folder);
      }
   }

   /** The numbered gaps, as many as the prompt's bound holds. */
   static String prompt(List<AskedField> fields) {
      StringBuilder prompt = new StringBuilder(INSTRUCTIONS);
      IntStream.range(0, fields.size()).mapToObj(index -> line(index + 1, fields.get(index)))
            .takeWhile(line -> prompt.length() + line.length() <= LONGEST_PROMPT).forEach(prompt::append);
      return prompt.toString();
   }

   private static String line(int number, AskedField field) {
      return number + ". " + field.operation() + " " + field.path() + " (" + field.name() + "): " + field.schema()
            + "\n";
   }

   private Optional<String> output(Path executable, Path folder, String prompt) {
      return start(List.of(executable.toString(), "--prompt=" + prompt, "-s", "--model=" + settings.model(),
            "--deny-tool=shell", "--deny-tool=write"), folder).flatMap(this::answer);
   }

   private Optional<String> answer(Process process) {
      try {
         CompletableFuture<Optional<byte[]>> read = CompletableFuture.supplyAsync(() -> bounded(process));
         if (!process.waitFor(settings.timeout().toMillis(), TimeUnit.MILLISECONDS)) {
            return failed(process, "did not answer in time");
         }
         Optional<byte[]> bytes = read.get(settings.timeout().toMillis(), TimeUnit.MILLISECONDS);
         if (process.exitValue() != 0 || bytes.isEmpty()) {
            return failed(process, "ended with exit code " + process.exitValue() + " or too long an answer");
         }
         return bytes.map(content -> new String(content, StandardCharsets.UTF_8));
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         return failed(process, "was interrupted");
      } catch (ExecutionException | TimeoutException unread) {
         return failed(process, "gave an output that could not be read");
      }
   }

   /** The started process; none when it cannot start, which answers nothing. */
   private static Optional<Process> start(List<String> arguments, Path folder) {
      try {
         Process process = new ProcessBuilder(arguments).directory(folder.toFile())
               .redirectError(ProcessBuilder.Redirect.DISCARD).start();
         process.getOutputStream().close();
         return Optional.of(process);
      } catch (IOException notStarted) {
         LOG.warning("Copilot CLI could not start: the gaps of this generation stay without AI value");
         return Optional.empty();
      }
   }

   /**
    * Its standard output, none beyond {@value #LONGEST_OUTPUT} bytes: the process
    * is then killed at once.
    */
   private static Optional<byte[]> bounded(Process process) {
      try (InputStream output = process.getInputStream()) {
         byte[] read = output.readNBytes(LONGEST_OUTPUT + 1);
         if (read.length > LONGEST_OUTPUT) {
            process.destroyForcibly();
            return Optional.empty();
         }
         return Optional.of(read);
      } catch (IOException unreadable) {
         return Optional.empty();
      }
   }

   private static Optional<String> failed(Process process, String reason) {
      process.descendants().forEach(ProcessHandle::destroyForcibly);
      process.destroyForcibly();
      LOG.warning(() -> "Copilot CLI " + reason + ": the gaps of this generation stay without AI value");
      return Optional.empty();
   }

   /** The first JSON object of the output, from its first { to its last }. */
   private static Optional<JsonNode> jsonObject(String output) {
      int start = output.indexOf('{');
      int end = output.lastIndexOf('}');
      if (start < 0 || end < start) {
         return Optional.empty();
      }
      try {
         return Optional.of(JSON.readTree(output.substring(start, end + 1))).filter(JsonNode::isObject);
      } catch (JsonProcessingException notJson) {
         return Optional.empty();
      }
   }

   /** One answer per gap, by its number: a number, a string or a boolean. */
   private static List<Optional<String>> values(JsonNode answer, int gaps) {
      return IntStream.rangeClosed(1, gaps).mapToObj(number -> answer.path(String.valueOf(number)))
            .map(CopilotCliEngine::scalar).toList();
   }

   private static Optional<String> scalar(JsonNode value) {
      if (!value.isNumber() && !value.isTextual() && !value.isBoolean()) {
         return Optional.empty();
      }
      try {
         return Optional
               .of(value.isBigDecimal() ? value.decimalValue().toPlainString() : JSON.writeValueAsString(value));
      } catch (JsonProcessingException unwritable) {
         return Optional.empty();
      }
   }

   private static Path emptyFolder() {
      try {
         return Files.createTempDirectory("foundry-copilot-");
      } catch (IOException noFolder) {
         throw new UncheckedIOException(noFolder);
      }
   }

   private static void delete(Path folder) {
      try (Stream<Path> paths = Files.walk(folder)) {
         paths.sorted(Comparator.reverseOrder()).forEach(path -> path.toFile().delete());
      } catch (IOException undeleted) {
         LOG.warning(() -> "The working folder of Copilot CLI could not be deleted");
      }
   }

   /** The model it names and how long one run may take. */
   private record Settings(String model, Duration timeout) {
   }
}
