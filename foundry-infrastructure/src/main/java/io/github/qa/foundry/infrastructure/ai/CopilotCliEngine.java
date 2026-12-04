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
import java.nio.file.Path;
import java.time.Duration;
import java.util.Comparator;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Semaphore;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;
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
 * {@link #PASSED_ENVIRONMENT}: none of the instance's other secrets. At most
 * {@code concurrentRuns} run at once; a question beyond them is answered
 * nothing. Its output is read up to {@value #LONGEST_OUTPUT} bytes and its run
 * bounded by the timeout: beyond either, the process and the processes it
 * started are killed and nothing is answered, as for an exit code other than 0,
 * a process that cannot start or an output without one JSON object. A number of
 * the answer whose scale or precision goes beyond {@value #LONGEST_NUMBER} is
 * no answer. The prompt holds the gaps only (operation, path, field name and
 * schema), never a value, and the skills of the company and of the team as
 * instructions (E4.1): they never add an argument, a tool or a setting, the
 * argument list above being fixed; neither the prompt nor the output is logged.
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
   private static final Pattern MODEL = Pattern.compile("[A-Za-z0-9][A-Za-z0-9._:-]{0,63}");
   private static final Logger LOG = Logger.getLogger(CopilotCliEngine.class.getName());

   private final Optional<Path> command;
   private final Settings settings;
   private final Map<String, String> environment;
   private final Semaphore runs;
   private final ExecutorService readers;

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
      int bounded = Math.max(1, concurrentRuns);
      this.runs = new Semaphore(bounded);
      this.readers = Executors.newFixedThreadPool(bounded, task -> {
         Thread reader = new Thread(task, "copilot-cli-output");
         reader.setDaemon(true);
         return reader;
      });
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
      return run(executable, question);
   }

   private Optional<AiAnswer> run(Path executable, AiQuestion question) {
      Optional<Path> folder = emptyFolder();
      if (folder.isEmpty()) {
         runs.release();
      }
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
      Optional<Process> started = start(List.of(executable.toString(), "--prompt=" + prompt, "-s",
            "--model=" + settings.model(), "--deny-tool=shell", "--deny-tool=write", "--disable-builtin-mcps"), folder);
      if (started.isEmpty()) {
         runs.release();
      }
      return started.flatMap(this::answer);
   }

   /**
    * Its output, read by a reader of its own: the run's permit is given back once
    * that reader ends, so that no more readers than runs are ever alive. The
    * processes it starts are noted while it runs and killed once it ends, so that
    * none keeps its output open after it.
    */
   private Optional<String> answer(Process process) {
      Set<ProcessHandle> started = new HashSet<>();
      long deadline = System.nanoTime() + settings.timeout().toNanos();
      CompletableFuture<Optional<byte[]>> read = CompletableFuture.supplyAsync(() -> bounded(process), readers);
      read.whenComplete((bytes, failure) -> runs.release());
      try {
         if (!ended(process, started, deadline)) {
            return failed(process, started, "did not answer in time");
         }
         end(started);
         Optional<byte[]> bytes = read.get(Math.max(0, deadline - System.nanoTime()), TimeUnit.NANOSECONDS);
         if (process.exitValue() != 0 || bytes.isEmpty()) {
            return failed(process, started, "ended with exit code " + process.exitValue() + " or too long an answer");
         }
         return bytes.map(content -> new String(content, StandardCharsets.UTF_8));
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         return failed(process, started, "was interrupted");
      } catch (ExecutionException | TimeoutException unread) {
         return failed(process, started, "gave an output that could not be read in time");
      }
   }

   /** Whether it ended before the deadline, noting the processes it started. */
   private static boolean ended(Process process, Set<ProcessHandle> started, long deadline)
         throws InterruptedException {
      while (System.nanoTime() < deadline) {
         process.descendants().forEach(started::add);
         if (process.waitFor(WATCH.toMillis(), TimeUnit.MILLISECONDS)) {
            return true;
         }
      }
      return false;
   }

   /** The started process; none when it cannot start, which answers nothing. */
   private Optional<Process> start(List<String> arguments, Path folder) {
      try {
         ProcessBuilder builder = new ProcessBuilder(arguments).directory(folder.toFile())
               .redirectError(ProcessBuilder.Redirect.DISCARD);
         builder.environment().clear();
         builder.environment().putAll(environment);
         Process process = builder.start();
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

   private static Optional<String> failed(Process process, Set<ProcessHandle> started, String reason) {
      process.descendants().forEach(started::add);
      process.destroyForcibly();
      end(started);
      try {
         process.getInputStream().close();
      } catch (IOException unclosed) {
         LOG.fine("The output of Copilot CLI could not be closed");
      }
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

   /**
    * The model it names, how long one run may take and the team spaces it serves.
    */
   private record Settings(String model, Duration timeout, EnabledSpaces spaces) {
   }
}
