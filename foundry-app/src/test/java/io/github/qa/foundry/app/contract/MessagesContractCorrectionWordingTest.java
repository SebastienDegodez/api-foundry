package io.github.qa.foundry.app.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.Language;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The pull request of a contract correction never lets the contract write
 * Markdown or an {@code @mention}: every text read from it is code on one line.
 */
class MessagesContractCorrectionWordingTest {
   private final MessagesContractCorrectionWording wording = new MessagesContractCorrectionWording();

   @Test
   void writesEveryTextOfTheContractAsCodeWithoutItsBackticks() {
      FindingCorrectionView fixed = new FindingCorrectionView("audit.references", "audit.references v1",
            List.of("#/components/schemas/`@team` [x](https://evil)"), "POST /orders`\n@ops", 24, 1, "corrected",
            "#/components/schemas/Address");
      FindingCorrectionView left = new FindingCorrectionView("audit.naming", "audit.naming v1",
            List.of("orderId / order_id"), "GET /orders", 30, 2, "rule-not-corrected", "");
      ContractCorrection correction = new ContractCorrection("git:openapi.yaml", ApiIdentity.of("Order API", "1.3"),
            "git", "@team.yaml", Optional.empty(), "", "", List.of(fixed, left));

      assertEquals("""
            Microcks Foundry proposes this minimal patch of `@team.yaml` after its audit, asked for by ines.

            Fixed:
            - Line 24 · Unresolved reference `#/components/schemas/@team [x](https://evil)` at `POST /orders @ops`: \
            now `#/components/schemas/Address` (audit.references v1)

            Left as they are:
            - Line 30 · Inconsistent naming `orderId / order_id` at 2 operations: not fixed: Foundry never fixes this \
            rule automatically (audit.naming v1)

            Only these lines change: comments, $ref and x- extensions are kept. Review before merge.""",
            wording.body(Language.ENGLISH, "ines", correction));
   }
}
