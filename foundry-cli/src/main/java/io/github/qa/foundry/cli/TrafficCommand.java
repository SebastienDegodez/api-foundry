package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import java.io.PrintStream;
import java.nio.file.Path;
import java.util.concurrent.Callable;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry traffic --har <file>}: imports a HAR file into the traffic of
 * the team space, as zone 3 of the Sources screen does (E2.17, E5.4), through
 * the same HTTP resource. A file Foundry refuses (a credential in a header, too
 * large) ends with {@code 1} and its reason.
 */
@Command(name = "traffic", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class TrafficCommand implements Callable<Integer>, Spoken {
   @Option(names = "--har", required = true, paramLabel = "<file>", descriptionKey = "option.har")
   Path har;

   @Mixin
   InstanceOptions instance = new InstanceOptions();

   private final PrintStream output;
   private final Environment environment;
   private Messages messages;

   TrafficCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
      this.messages = new Messages(environment.language(null));
   }

   @Override
   public Integer call() {
      messages = new Messages(environment.language(instance.language));
      JsonNode imported = FoundryConnection.of(environment, instance, messages).importHar(har);
      output.println(messages.text("traffic.imported", imported.path("exchanges").asInt(),
            imported.path("ignored").asInt(), imported.path("incomplete").asLong()));
      return ExitCode.VALID;
   }

   @Override
   public Messages messages() {
      return messages;
   }
}
