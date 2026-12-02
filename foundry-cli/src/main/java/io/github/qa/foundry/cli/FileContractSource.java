package io.github.qa.foundry.cli;

import io.github.qa.foundry.domain.design.ContractDocument;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;

/** A contract file on disk, named after its file name. */
record FileContractSource(Path file) implements ContractSource {
   @Override
   public ContractDocument read() {
      try {
         return new ContractDocument(file.getFileName().toString(), Files.readString(file, StandardCharsets.UTF_8));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(file.toString(), unreadable);
      }
   }
}
