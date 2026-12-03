package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.proposal.query.ContractCorrections.PreparedCorrection;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * What the checks of E1.10 read before the pull request of a correction: the
 * corrected text as the contract, no file, the pull request text; the subject
 * is named by the file name without folders nor extension.
 */
class CorrectionCandidateTest {
   @Test
   void theCorrectedTextIsTheContractAndNoFileLeaves() {
      DeliveryCandidate candidate = prepared("contracts/order-api.yaml").candidate();

      assertEquals(List.of(), candidate.files().paths());
      assertEquals(List.of("contracts/order-api.yaml", "fixed"), candidate.contract()
            .map(contract -> List.of(contract.path().value(), contract.content().value())).orElseThrow());
      assertEquals("foundry: fix", candidate.content().description().title().value());
      assertEquals("order-api", candidate.proposed().subject().fileStem().value());
   }

   @Test
   void aFileNameWithoutExtensionOrStartingWithADotKeepsItsName() {
      assertEquals(List.of("openapi", "README", ".foundry", "v1.2.order-api"),
            List.of("openapi.yaml", "docs/README", ".foundry", "a/v1.2.order-api.yml").stream()
                  .map(path -> prepared(path).candidate().proposed().subject().fileStem().value()).toList());
   }

   private static PreparedCorrection prepared(String path) {
      ContractCorrection correction = new ContractCorrection("git:" + path, ApiIdentity.of("Order API", "1.3"), "git",
            path, Optional.empty(), "current", "fixed", List.of());
      return new PreparedCorrection(correction, null, new DocumentPath(path), new FileRevision("current", "fixed"),
            new PullRequestText("foundry: fix", "body"));
   }
}
