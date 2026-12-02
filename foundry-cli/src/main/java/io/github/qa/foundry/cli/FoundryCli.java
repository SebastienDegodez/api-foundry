package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import java.io.PrintStream;
import java.util.Map;

/**
 * Entry point and composition root of the CLI ({@code foundry}): wires the use
 * cases of foundry-application to the adapters of foundry-infrastructure with
 * constructors, without Quarkus (E1.6).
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
      System.exit(new FoundryCli().run(arguments, System.out, System.err, System.getenv()));
   }

   /** Runs one command and answers its exit code. */
   public int run(String[] arguments, PrintStream output, PrintStream errors, Map<String, String> environment) {
      return 0;
   }
}
