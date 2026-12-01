package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import java.nio.charset.StandardCharsets;
import java.util.List;

/**
 * Double of the archive writer: answers the files' paths as bytes. The real ZIP
 * writer is proven in foundry-app.
 */
final class FixedArchiveWriter implements ArchiveWriter {
   @Override
   public byte[] pack(List<ProposedFile> files) {
      return String.join("\n", files.stream().map(ProposedFile::path).toList()).getBytes(StandardCharsets.UTF_8);
   }
}
