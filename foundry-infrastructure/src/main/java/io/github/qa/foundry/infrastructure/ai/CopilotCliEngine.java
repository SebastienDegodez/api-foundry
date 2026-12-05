package io.github.qa.foundry.infrastructure.ai;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiEngine;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.port.EngineConnection;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import java.io.IOException;
import java.io.InputStream;
import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.InvalidPathException;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.time.Duration;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.Semaphore;
import java.util.concurrent.TimeUnit;
import java.util.logging.Logger;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * GitHub Copilot CLI as the AI engine of the instance (E4.5, PRD §18): enabled
 * when the instance names an executable it can run (a path, or a bare name
 * found on {@code PATH}) and a model; it answers only for the provider
 * {@code copilot-cli}. Each question runs the executable once as a subprocess,
 * from an argument list and never through a shell: the prompt is one argument
 * {@code --prompt=…}, with {@code -s} (only the answer), {@code --model=…}, its
 * shell and write tools denied, no tool allowed and its built-in MCP servers
 * disabled, so that a prompt cannot make it act with the instance's token. It
 * runs in an empty working folder, deleted afterwards, its standard input
 * closed, its errors discarded, and with an environment holding only
 * {@link #PASSED_ENVIRONMENT}: none of the instance's other secrets, and never
 * {@code GITHUB_TOKEN}, often a pipeline's repository token with other rights
 * than Copilot's. At most {@code concurrentRuns} run at once; a question beyond
 * them is answered nothing. Its output goes to a file beside its working
 * folder, never to a pipe, so that a process it leaves behind holds neither a
 * run nor a reader (it may go on writing to that file, deleted with its folder,
 * until it ends): the file, never a link, is read up to
 * {@value #LONGEST_OUTPUT} bytes and the run bounded by the timeout: beyond
 * either, the process and the processes it started are killed and nothing is
 * answered, as for an exit code other than 0, a process that cannot start or an
 * output without one JSON object. A number of the answer whose scale or
 * precision goes beyond {@value #LONGEST_NUMBER} is no answer. The prompt holds
 * the gaps only (operation, path, field name and schema), never a value, and
 * the skills of the company and of the team as instructions (E4.1): they never
 * add an argument, a tool or a setting, the argument list above being fixed;
 * neither the prompt nor the output is logged.
 */
public final class CopilotCliEngine implements AiEngine {
   static final AiProvider PROVIDER = new AiProvider("copilot-cli");
   static final int LONGEST_OUTPUT = 64 * 1024;
   static final int LONGEST_PROMPT = AiPrompt.LONGEST;
   static final int LONGEST_NUMBER = AiAnswerText.LONGEST_NUMBER;
   static final int CONCURRENT_RUNS = 2;
   static final Set<String> PASSED_ENVIRONMENT = Set.of("PATH", "HOME", "COPILOT_GITHUB_TOKEN", "GH_TOKEN",
         "COPILOT_HOME", "COPILOT_GH_HOST", "GH_HOST", "HTTPS_PROXY", "HTTP_PROXY", "NO_PROXY", "https_proxy",
         "http_proxy", "no_proxy", "NODE_EXTRA_CA_CERTS");
   /** Where its token comes from, as the administrator reads it. */
   static final String TOKEN = "COPILOT_GITHUB_TOKEN";
   private static final Duration WATCH = Duration.ofMillis(20);
   private static final String WORK = "work";
   private static final String OUTPUT = "output";
   private static final Pattern MODEL = Pattern.compile("[A-Za-z0-9][A-Za-z0-9._:-]{0,63}");
   private static final Logger LOG = Logger.getLogger(CopilotCliEngine.class.getName());

   private final Optional<Path> command;
   private final Settings settings;
   private final Map<String, String> environment;
   private final Semaphore runs;

   /**
    * The engine of this executable and model, with at most
    * {@value #CONCURRENT_RUNS} runs at once and the instance's environment.
    */
   public CopilotCliEngine(Path command, String model, Duration timeout) {
      this(command, model, timeout, CONCURRENT_RUNS, System.getenv());
   }

   /**
    * The engine of this executable and model; enabled only when both are given,
    * the executable can be run and the model is a model name. A relative
    * executable is resolved from the current folder, not from the empty folder it
    * runs in; a bare name is looked for on the {@code PATH} of the environment.
    */
   public CopilotCliEngine(Path command, String model, Duration timeout, int concurrentRuns,
         Map<String, String> environment) {
      this(command, model, timeout, concurrentRuns, environment, EnabledSpaces.every());
   }

   /**
    * The same engine, serving only the team spaces the administrator enabled it
    * for (E4.5).
    */
   public CopilotCliEngine(Path command, String model, Duration timeout, int concurrentRuns,
         Map<String, String> environment, EnabledSpaces spaces) {
      this.environment = passed(environment);
      this.command = Optional.ofNullable(command).filter(path -> model != null && MODEL.matcher(model).matches())
            .flatMap(path -> executable(path, this.environment));
      this.settings = new Settings(Optional.ofNullable(model).orElse(""), timeout, spaces);
      this.runs = new Semaphore(Math.max(1, concurrentRuns));
   }

   @Override
   public List<EnabledEngine> enabled() {
      return command.map(path -> List.of(new EnabledEngine(PROVIDER, settings.model(), settings.spaces(),
            new EngineConnection(path.toString(), TOKEN)))).orElse(List.of());
   }

   @Override
   public Optional<AiAnswer> fill(AiQuestion question) {
      return command.filter(path -> PROVIDER.equals(question.provider())).flatMap(path -> admitted(path, question));
   }

   /** The run, when fewer than the bound run already; nothing otherwise. */
   private Optional<AiAnswer> admitted(Path executable, AiQuestion question) {
      if (!runs.tryAcquire()) {
         LOG.warning(
               "Copilot CLI already runs as many times as allowed: the gaps of this generation stay without AI value");
         return Optional.empty();
      }
      try {
         return run(executable, question);
      } finally {
         runs.release();
      }
   }

   private Optional<AiAnswer> run(Path executable, AiQuestion question) {
      Optional<Path> folder = emptyFolder();
      try {
         return folder.flatMap(empty -> output(executable, empty, AiPrompt.of(question)))
               .flatMap(AiAnswerText::jsonObject)
               .map(answer -> new AiAnswer(settings.model(), AiAnswerText.values(answer, question.fields().size()),
                     AiAnswerText.skills(answer, question.fields().size())));
      } finally {
         folder.ifPresent(CopilotCliEngine::delete);
      }
   }

   /** The numbered gaps, as many as the prompt's bound holds. */
   static String prompt(List<AskedField> fields) {
      return AiPrompt.of(fields);
   }

   private Optional<String> output(Path executable, Path folder, String prompt) {
      Path output = folder.resolve(OUTPUT);
      return start(List.of(executable.toString(), "--prompt=" + prompt, "-s", "--model=" + settings.model(),
            "--deny-tool=shell", "--deny-tool=write", "--disable-builtin-mcps"), folder.resolve(WORK), output)
            .flatMap(process -> answer(process, output));
   }

   /**
    * Its output, read from its file once it ended. The processes it starts are
    * noted while it runs and killed once it ends; one that escapes them (started
    * between two looks, or no longer its descendant) only writes to a file deleted
    * with its folder.
    */
   private Optional<String> answer(Process process, Path output) {
      Set<ProcessHandle> started = new HashSet<>();
      long deadline = System.nanoTime() + settings.timeout().toNanos();
      try {
         Ending ending = ended(process, output, started, deadline);
         if (ending != Ending.ENDED) {
            return failed(process, started, ending.reason);
         }
         end(started);
         Optional<byte[]> bytes = bounded(output);
         if (process.exitValue() != 0 || bytes.isEmpty()) {
            return failed(process, started, "ended with exit code " + process.exitValue() + " or too long an answer");
         }
         return bytes.map(content -> new String(content, StandardCharsets.UTF_8));
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         return failed(process, started, "was interrupted");
      }
   }

   /**
    * How it ended: before the deadline, or killed for its time or for too long an
    * output, noting the processes it started.
    */
   private static Ending ended(Process process, Path output, Set<ProcessHandle> started, long deadline)
         throws InterruptedException {
      while (System.nanoTime() < deadline) {
         process.descendants().forEach(started::add);
         if (size(output) > LONGEST_OUTPUT) {
            return Ending.TOO_LONG;
         }
         if (process.waitFor(WATCH.toMillis(), TimeUnit.MILLISECONDS)) {
            return Ending.ENDED;
         }
      }
      return Ending.TIMED_OUT;
   }

   private static long size(Path output) {
      try {
         return Files.size(output);
      } catch (IOException unread) {
         return 0;
      }
   }

   /**
    * The started process, its output going to its file; none when it cannot start
    * or its standard input cannot be closed, which answers nothing.
    */
   private Optional<Process> start(List<String> arguments, Path folder, Path output) {
      Process process;
      try {
         ProcessBuilder builder = new ProcessBuilder(arguments).directory(Files.createDirectory(folder).toFile())
               .redirectOutput(output.toFile()).redirectError(ProcessBuilder.Redirect.DISCARD);
         builder.environment().clear();
         builder.environment().putAll(environment);
         process = builder.start();
      } catch (IOException notStarted) {
         LOG.warning("Copilot CLI could not start: the gaps of this generation stay without AI value");
         return Optional.empty();
      }
      try {
         process.getOutputStream().close();
         return Optional.of(process);
      } catch (IOException unclosed) {
         return failed(process, new HashSet<>(), "kept its standard input open");
      }
   }

   /** Its output, none beyond {@value #LONGEST_OUTPUT} bytes. */
   private static Optional<byte[]> bounded(Path output) {
      try (InputStream read = Files.newInputStream(output, LinkOption.NOFOLLOW_LINKS)) {
         return Optional.of(read.readNBytes(LONGEST_OUTPUT + 1)).filter(bytes -> bytes.length <= LONGEST_OUTPUT);
      } catch (IOException unreadable) {
         return Optional.empty();
      }
   }

   private static <T> Optional<T> failed(Process process, Set<ProcessHandle> started, String reason) {
      process.descendants().forEach(started::add);
      process.destroyForcibly();
      end(started);
      LOG.warning(() -> "Copilot CLI " + reason + ": the gaps of this generation stay without AI value");
      return Optional.empty();
   }

   private static void end(Set<ProcessHandle> started) {
      started.forEach(ProcessHandle::destroyForcibly);
   }

   private static Optional<Path> emptyFolder() {
      try {
         return Optional.of(Files.createTempDirectory("foundry-copilot-"));
      } catch (IOException noFolder) {
         LOG.warning("No working folder for Copilot CLI: the gaps of this generation stay without AI value");
         return Optional.empty();
      }
   }

   /**
    * Only the variables Copilot CLI needs: its path, home, token, host and proxy.
    */
   private static Map<String, String> passed(Map<String, String> environment) {
      return environment.entrySet().stream().filter(variable -> PASSED_ENVIRONMENT.contains(variable.getKey()))
            .collect(Collectors.toUnmodifiableMap(Map.Entry::getKey, Map.Entry::getValue));
   }

   /**
    * The executable to run, when it can be run: a path as it is, made absolute; a
    * bare name, the first one on the {@code PATH}.
    */
   private static Optional<Path> executable(Path command, Map<String, String> environment) {
      if (command.isAbsolute() || command.getParent() != null) {
         return Optional.of(command.toAbsolutePath()).filter(Files::isExecutable);
      }
      return Stream.of(environment.getOrDefault("PATH", "").split(File.pathSeparator))
            .filter(folder -> !folder.isBlank()).flatMap(folder -> resolved(folder, command))
            .filter(Files::isExecutable).findFirst().map(Path::toAbsolutePath);
   }

   private static Stream<Path> resolved(String folder, Path command) {
      try {
         return Stream.of(Path.of(folder).resolve(command));
      } catch (InvalidPathException invalid) {
         return Stream.empty();
      }
   }

   private static void delete(Path folder) {
      try (Stream<Path> paths = Files.walk(folder)) {
         paths.sorted(Comparator.reverseOrder()).forEach(path -> path.toFile().delete());
      } catch (IOException undeleted) {
         LOG.warning(() -> "The working folder of Copilot CLI could not be deleted");
      }
   }

   /** How a run ended, and why a run that did not end in time failed. */
   private enum Ending {
      ENDED("ended"), TIMED_OUT("did not answer in time"), TOO_LONG("gave too long an answer");

      private final String reason;

      Ending(String reason) {
         this.reason = reason;
      }
   }

   /**
    * The model it names, how long one run may take and the team spaces it serves.
    */
   private record Settings(String model, Duration timeout, EnabledSpaces spaces) {
   }
}
