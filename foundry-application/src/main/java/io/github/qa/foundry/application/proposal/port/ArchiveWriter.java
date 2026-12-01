package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.ProposedFile;
import java.util.List;

/**
 * Packs files into one archive, entries in the given order, and returns its
 * content.
 */
public interface ArchiveWriter {
   byte[] pack(List<ProposedFile> files);
}
