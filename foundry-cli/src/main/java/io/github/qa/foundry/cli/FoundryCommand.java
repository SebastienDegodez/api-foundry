package io.github.qa.foundry.cli;

import picocli.CommandLine.Command;
import picocli.CommandLine.Model.CommandSpec;
import picocli.CommandLine.ParameterException;
import picocli.CommandLine.Spec;

/** The top command, {@code foundry}: it only holds its commands. */
@Command(name = "foundry", mixinStandardHelpOptions = true, version = "foundry", resourceBundle = "i18n.cli-messages")
final class FoundryCommand implements Runnable {
   @Spec
   CommandSpec spec;

   @Override
   public void run() {
      throw new ParameterException(spec.commandLine(),
            "Missing command: generate, review, audit, traffic, divergences, workflows, correction or pr");
   }
}
