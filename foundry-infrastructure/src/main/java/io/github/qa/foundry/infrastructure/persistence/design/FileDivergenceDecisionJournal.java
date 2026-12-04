package io.github.qa.foundry.infrastructure.persistence.design;

import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.file.Path;
import java.util.List;

/**
 * The divergence decisions of each team space, kept on disk (E2.10, PRD §11
 * Audit): one JSON object per line in
 * {@code <directory>/<team space>/divergence-decisions.jsonl}.
 */
public final class FileDivergenceDecisionJournal implements DivergenceDecisionJournal {
   private final Path directory;

   public FileDivergenceDecisionJournal(Path directory) {
      this.directory = directory;
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, DivergenceDecided decided) {
      // not yet written
   }

   @Override
   public List<DivergenceDecided> decisions(TeamSpaceId teamSpaceId, int limit) {
      return List.of();
   }

   Path directory() {
      return directory;
   }
}
