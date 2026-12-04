package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.SourceContract;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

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

   @Override
   public CheckReport check(DeliveryCandidate candidate) {
      return check(candidate, ParsedContract.of(candidate.contract()));
   }

   /**
    * Each candidate against its contract, each contract parsed once for the call:
    * a preview checks each of its workflows against the same contract. Nothing is
    * kept after the call.
    */
   @Override
   public List<CheckReport> checkEach(List<DeliveryCandidate> candidates) {
      Map<Optional<SourceContract>, ParsedContract> parsed = new HashMap<>();
      return candidates.stream()
            .map(candidate -> check(candidate, parsed.computeIfAbsent(candidate.contract(), ParsedContract::of)))
            .toList();
   }

   private CheckReport check(DeliveryCandidate candidate, ParsedContract contract) {
      List<ApiExamplesFile> files = ApiExamplesFile.of(candidate.files());
      return candidate.report(List.of(contract.validity(), examples.check(candidate.files()),
            contract.operationKeys(files), workflows.check(candidate.files())));
   }
}
