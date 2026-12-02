package io.github.qa.foundry.application.feature.proposalreview;

import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ExampleCorrector;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Examples files of the acceptance tests: one value of an example per line,
 * written {@code <operation> <item name> | <path> = <value>}. The rejection
 * filter drops the lines of the rejected items and the corrector rewrites the
 * value of one line. The real gateways edit APIExamples YAML
 * (YamlRejectionFilterTest, YamlExampleCorrectorTest, ReviewDecisionsApiIT).
 */
final class LineExamples implements RejectionFilter, ExampleCorrector {
   private static final String SEPARATOR = " | ";

   @Override
   public ProposedFiles withoutRejected(ProposedFiles files, List<ReviewItemKey> rejected) {
      List<String> dropped = rejected.stream().map(LineExamples::example).toList();
      return rewrite(files,
            line -> dropped.stream().anyMatch(example -> line.startsWith(example + SEPARATOR)) ? null : line);
   }

   @Override
   public ProposedFiles corrected(ProposedFiles files, ReviewItemKey key, Correction correction) {
      String corrected = line(key, correction.path().text(), "");
      return rewrite(files,
            line -> line.startsWith(corrected) ? line(key, correction.path().text(), correction.value().text()) : line);
   }

   /** How the scenarios write one value of an example in a file. */
   static String line(ReviewItemKey key, String path, String value) {
      return example(key) + SEPARATOR + path + " = " + value;
   }

   private static String example(ReviewItemKey key) {
      return key.operation().value() + " " + key.itemName().value();
   }

   private static ProposedFiles rewrite(ProposedFiles files, java.util.function.UnaryOperator<String> edit) {
      return new ProposedFiles(files.stream()
            .map(file -> new ProposedFile(file.path(),
                  file.content().lines().map(edit).filter(line -> line != null).collect(Collectors.joining("\n"))))
            .toList());
   }
}
