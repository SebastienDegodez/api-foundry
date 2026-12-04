package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import java.util.List;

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
      ParsedContract contract = ParsedContract.of(candidate.contract());
      List<ApiExamplesFile> files = ApiExamplesFile.of(candidate.files());
      return candidate.report(List.of(contract.validity(), examples.check(candidate.files()),
            contract.operationKeys(files), workflows.check(candidate.files())));
   }
}
