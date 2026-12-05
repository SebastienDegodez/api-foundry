package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractWithoutOperation;
import io.github.qa.foundry.domain.design.DuplicateAlgorithm;
import io.github.qa.foundry.domain.design.DuplicateOperation;
import io.github.qa.foundry.domain.design.TechniqueNotSupported;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.shared.ExamplesModeNotSupported;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.SeedMissing;
import io.github.qa.foundry.infrastructure.foundry.FoundryRefused;
import io.github.qa.foundry.infrastructure.foundry.FoundryUnreachable;
import java.io.PrintStream;
import java.io.UncheckedIOException;

/**
 * Turns what stopped a run into its message, in the person's language, and its
 * exit code: a usage error ({@code 64}), a check that failed ({@code 2}, also
 * when the Foundry instance blocks a delivery on its checks), any other refusal
 * of the core or of a file ({@code 1}).
 */
record Refusals(Messages messages, PrintStream errors) {
   int exitCode(Exception refusal) {
      return switch (refusal) {
         case UsageRefused usage -> print(ExitCode.USAGE, usage.message(messages));
         case TechniqueNotSupported technique ->
            print(ExitCode.USAGE, messages.text("TechniqueNotSupported", technique.technique()));
         case DeliveryBlocked blocked -> print(ExitCode.CHECK_FAILED, messages.text("DeliveryBlocked"));
         case FoundryRefused refused when "DeliveryBlocked".equals(refused.reason()) ->
            print(ExitCode.CHECK_FAILED, impossible(refused));
         default -> print(ExitCode.GENERATION_IMPOSSIBLE, impossible(refusal));
      };
   }

   private String impossible(Exception refusal) {
      return switch (refusal) {
         case ContractNotSupported unsupported -> messages.text("ContractNotSupported");
         case ContractNotReadable unreadable -> messages.text("ContractNotReadable." + unreadable.reason().name());
         case ContractWithoutOperation empty -> messages.text("ContractWithoutOperation");
         case DuplicateOperation duplicate -> messages.text("DuplicateOperation", duplicate.operation().value());
         case SeedMissing missing -> messages.text("SeedMissing", missing.file(), missing.key());
         case ExamplesModeNotSupported mode -> messages.text("ExamplesModeNotSupported", mode.mode());
         case PrLanguageNotSupported language -> messages.text("PrLanguageNotSupported", language.language());
         case DictionaryNotReadable dictionary -> messages.text("DictionaryNotReadable", dictionary.name().value());
         case MicrocksUnavailable unavailable -> messages.text("MicrocksUnavailable");
         case ImportedApiNotFound notFound -> messages.text("ImportedApiNotFound", notFound.api().displayName());
         case DuplicateAlgorithm duplicate -> messages.text("DuplicateAlgorithm", duplicate.algorithm().text(),
               duplicate.firstSource().name(), duplicate.secondSource().name());
         case UncheckedIOException file -> messages.text("FileError", file.getMessage());
         case FoundryRefused refused ->
            refused.getMessage().isBlank() ? messages.text("FoundryRefused", refused.status()) : refused.getMessage();
         case FoundryUnreachable unreachable -> messages.text("FoundryUnreachable", unreachable.address());
         default -> messages.text("GenerationImpossible", String.valueOf(refusal));
      };
   }

   private int print(int exitCode, String message) {
      errors.println(message);
      return exitCode;
   }
}
