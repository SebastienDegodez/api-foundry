package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ArchiveName;
import java.util.List;

/**
 * Read model of the examples archive: its name, its entries in snapshot order
 * and its content.
 */
public record ExamplesArchive(ArchiveName archiveName, List<String> entries, byte[] content) {
}
