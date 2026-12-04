package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.atomic.AtomicReference;

/**
 * The checks of E1.10 that read file formats: the contract through
 * swagger-parser, the APIExamples files against the v1alpha1 JSON schema of
 * Microcks and their operation keys against the contract, the Arazzo files
 * against the Arazzo JSON schema; the domain adds its checks on the files'
 * text.
 */
public final class ParsedDeliveryChecks implements DeliveryChecks {
   private final ApiExamplesSchemaCheck examples = new ApiExamplesSchemaCheck();
   private final ArazzoSchemaCheck workflows = new ArazzoSchemaCheck();
   /**
    * The contract parsed last: a preview checks each of its workflows against the
    * same contract, which is parsed once, not once per workflow.
    */
   private final AtomicReference<ParsedContract> last = new AtomicReference<>();

   @Override
   public CheckReport check(DeliveryCandidate candidate) {
      ParsedContract contract = Optional.ofNullable(last.get())
            .filter(parsed -> parsed.source().equals(candidate.contract()))
            .orElseGet(() -> remembered(ParsedContract.of(candidate.contract())));
      List<ApiExamplesFile> files = ApiExamplesFile.of(candidate.files());
      return candidate.report(List.of(contract.validity(), examples.check(candidate.files()),
            contract.operationKeys(files), workflows.check(candidate.files())));
   }

   private ParsedContract remembered(ParsedContract contract) {
      last.set(contract);
      return contract;
   }
}
