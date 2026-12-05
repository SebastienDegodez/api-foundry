package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.cli.FoundryCli;
import java.io.ByteArrayOutputStream;
import java.io.PrintStream;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.Map;
import java.util.stream.Stream;

/**
 * One run of the CLI ({@code foundry}) against this Foundry instance at its
 * test address (E5.4): its exit code, what it printed and what it refused.
 */
public record FoundryCliRun(int exitCode, String output, String errors) {
   public static FoundryCliRun of(URL index, String... arguments) {
      String[] withFoundry = Stream.concat(Stream.of(arguments), Stream.of("--foundry-url", index.toString()))
            .toArray(String[]::new);
      ByteArrayOutputStream output = new ByteArrayOutputStream();
      ByteArrayOutputStream errors = new ByteArrayOutputStream();
      int exitCode = new FoundryCli().run(withFoundry, new PrintStream(output, true, StandardCharsets.UTF_8),
            new PrintStream(errors, true, StandardCharsets.UTF_8), Map.of());
      return new FoundryCliRun(exitCode, output.toString(StandardCharsets.UTF_8),
            errors.toString(StandardCharsets.UTF_8));
   }
}
