package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.nio.charset.StandardCharsets;

/**
 * Double of the archive writer: answers the files' paths as bytes. The real ZIP
 * writer is proven in foundry-app.
 */
final class FixedArchiveWriter implements ArchiveWriter {
   @Override
   public byte[] pack(ProposedFiles files) {
      return String.join("\n", files.paths()).getBytes(StandardCharsets.UTF_8);
   }
}
