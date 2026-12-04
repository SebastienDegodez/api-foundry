package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.util.List;

/**
 * The {@code arazzo-1.1} check of one Arazzo document Foundry reads rather than
 * delivers (E3.8): the same Arazzo JSON schema and the same checks of ids and
 * step outputs as before any delivery (E3.3, §14 H8). Answers the details of
 * its findings, none when the document passes.
 */
public final class ArazzoValidation {
   private static final String FILE = "document.arazzo.yaml";

   private final ArazzoSchemaCheck check = new ArazzoSchemaCheck();

   public List<String> findings(String content) {
      return check.check(new ProposedFiles(List.of(new ProposedFile(FILE, content)))).findings().stream()
            .map(CheckFinding::detail).toList();
   }
}
