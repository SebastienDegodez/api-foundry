package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * Read Model: the contract files found, their count and their paths, and
 * whether the repository listed more files than were read (E5.6).
 */
public record FoundContracts(int count, List<String> paths, boolean truncated) {
}
