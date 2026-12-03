package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import java.io.FileDescriptor;
import java.io.FileOutputStream;
import java.io.OutputStreamWriter;
import java.io.PrintStream;
import java.io.PrintWriter;
import java.nio.charset.StandardCharsets;
import java.util.Map;
import picocli.CommandLine;

/**
 * Entry point and composition root of the CLI ({@code foundry}): wires the use
 * cases of foundry-application to the adapters of foundry-infrastructure with
 * constructors, without Quarkus (E1.6). A command line it does not understand
 * ends with exit code 64.
 */
public final class FoundryCli {
   private final ApiExamplesWriter apiExamplesWriter;

   public FoundryCli() {
      this(new YamlApiExamplesWriter());
   }

   FoundryCli(ApiExamplesWriter apiExamplesWriter) {
      this.apiExamplesWriter = apiExamplesWriter;
   }

   public static void main(String[] arguments) {
      System.exit(new FoundryCli().run(arguments, utf8(FileDescriptor.out), utf8(FileDescriptor.err), System.getenv()));
   }

   /** The report is UTF-8 whatever the locale of the pipeline's shell. */
   private static PrintStream utf8(FileDescriptor descriptor) {
      return new PrintStream(new FileOutputStream(descriptor), true, StandardCharsets.UTF_8);
   }

   /** Runs one command and answers its exit code. */
   public int run(String[] arguments, PrintStream output, PrintStream errors, Map<String, String> variables) {
      Environment environment = new Environment(variables);
      GenerateCommand generate = new GenerateCommand(apiExamplesWriter, output, errors, environment);
      ReviewCommand review = new ReviewCommand(output, environment);
      AuditCommand audit = new AuditCommand(output, environment);
      CommandLine foundry = new CommandLine(new FoundryCommand()).addSubcommand(generate).addSubcommand(review)
            .addSubcommand(audit).setCaseInsensitiveEnumValuesAllowed(true)
            .setOut(new PrintWriter(new OutputStreamWriter(output, StandardCharsets.UTF_8), true))
            .setErr(new PrintWriter(new OutputStreamWriter(errors, StandardCharsets.UTF_8), true));
      foundry.setParameterExceptionHandler((refusal, unused) -> {
         errors.println(refusal.getMessage());
         refusal.getCommandLine().usage(errors);
         return ExitCode.USAGE;
      });
      foundry.setExecutionExceptionHandler((refusal, commandLine, parsed) -> new Refusals(
            messages(parsed.hasSubcommand() ? parsed.subcommand().commandSpec().name() : "", generate, review, audit),
            errors).exitCode(refusal));
      return foundry.execute(arguments);
   }

   /** The messages of the command that ran, in the language it was asked. */
   private static Messages messages(String command, GenerateCommand generate, ReviewCommand review,
         AuditCommand audit) {
      return switch (command) {
         case "review" -> review.messages();
         case "audit" -> audit.messages();
         default -> generate.messages();
      };
   }
}
