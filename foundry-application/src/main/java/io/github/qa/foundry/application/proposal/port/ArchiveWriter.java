package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.ProposedFiles;

/**
 * Packs files into one archive, entries in the given order, and returns its
 * content.
 */
public interface ArchiveWriter {
   byte[] pack(ProposedFiles files);
}
