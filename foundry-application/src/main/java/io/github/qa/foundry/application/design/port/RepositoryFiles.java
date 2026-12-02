package io.github.qa.foundry.application.design.port;

import java.util.List;

/**
 * The files of a branch as a forge lists them (E5.6): their paths, and whether
 * the list is cut short (the forge truncated it, or it holds more entries than
 * Foundry reads), so that a count is never silently low.
 */
public record RepositoryFiles(List<String> paths, boolean truncated) {
   public RepositoryFiles {
      paths = List.copyOf(paths);
   }
}
