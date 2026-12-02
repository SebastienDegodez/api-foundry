package io.github.qa.foundry.application.feature.decisionjournal;

import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Rejection filter of the acceptance tests: their files hold one example per
 * line, written {@code <operation> <item name>}, and the filter drops the lines
 * of the rejected items. The real filter edits APIExamples YAML
 * (YamlRejectionFilterTest, DecisionJournalApiIT).
 */
public final class LineRejectionFilter implements RejectionFilter {
   @Override
   public ProposedFiles withoutRejected(ProposedFiles files, List<ReviewItemKey> rejected) {
      List<String> dropped = rejected.stream().map(LineRejectionFilter::line).toList();
      return new ProposedFiles(files.stream()
            .map(file -> new ProposedFile(file.path(),
                  file.content().lines().filter(line -> !dropped.contains(line)).collect(Collectors.joining("\n"))))
            .toList());
   }

   /** How the scenarios write an example in a file. */
   public static String line(ReviewItemKey key) {
      return key.operation().value() + " " + key.itemName().value();
   }
}
