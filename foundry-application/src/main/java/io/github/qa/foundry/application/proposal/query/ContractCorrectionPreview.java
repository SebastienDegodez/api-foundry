package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import java.util.List;

/**
 * Read model of the pull request a contract correction would open (E1.9, E1.15;
 * PRD §19, Prévisualisation avant PR, zone 3): the contract, its file, the
 * repository and branch it would land on, whether it can be delivered there,
 * its added and removed lines and its diff, why each change, the title and body
 * in the team space's language, the corrected text to download and its digest,
 * which the pull request must still hold when it opens; the compatibility of
 * the corrected contract with the current one (E1.14); and the checks of E1.10
 * run on the corrected contract and the pull request text, as before any
 * delivery (PRD §19, Prévisualisation avant PR, zone 5).
 */
public record ContractCorrectionPreview(String contract, String apiName, String apiVersion, String source, String path,
      Target target, boolean deliverable, String branch, int addedLines, int removedLines, List<DiffLine> diff,
      List<FindingCorrectionView> corrections, long corrected, String title, String body, String revised, String digest,
      ContractCompatibility compatibility, DeliveryVerdict checks) {
   /**
    * The repository and base branch the pull request opens onto, the primary
    * source the contract was read from; empty names for a contract read in
    * Microcks.
    */
   public record Target(String forge, String repository, String base) {
   }
}
