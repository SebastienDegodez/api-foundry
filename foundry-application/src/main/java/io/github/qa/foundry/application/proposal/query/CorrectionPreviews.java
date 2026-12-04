package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview.Target;
import io.github.qa.foundry.application.proposal.query.ContractCorrections.PreparedCorrection;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.LineDifferences;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * The preview of the pull request of a prepared correction, after an audit or
 * to the traffic (E1.9, E1.15, E2.10): its file, diff, why each change, title
 * and body, and whether it can be delivered: only a contract of the team's
 * repository that the team space allows, with at least one change (E2.4, §11
 * Isolation); its compatibility with the current contract (E1.14); and the
 * checks of E1.10 on what the pull request would carry. Nothing is written.
 */
final class CorrectionPreviews {
   private static final Target NO_TARGET = new Target("", "", "");

   private final RepositoryAccess access;
   private final DeliveryChecks checks;

   CorrectionPreviews(RepositoryAccess access, DeliveryChecks checks) {
      this.access = access;
      this.checks = checks;
   }

   ContractCorrectionPreview preview(TeamSpaceId teamSpaceId, PreparedCorrection prepared) {
      ContractCorrection correction = prepared.correction();
      LineDifferences differences = prepared.revision().differences();
      Target target = correction.branch().map(base -> new Target(base.repository().forge().identifier(),
            base.repository().value(), base.branch().value())).orElse(NO_TARGET);
      return new ContractCorrectionPreview(correction.contract(), correction.api().name().value(),
            correction.api().version().value(), correction.source(), correction.path(), target,
            deliverable(teamSpaceId, correction), branch(prepared), differences.added(), differences.removed(),
            differences.stream().map(line -> new DiffLine(LineKind.valueOf(line.change().name()), line.text()))
                  .toList(),
            correction.corrections(), correction.corrected(), prepared.description().title().value(),
            prepared.description().body().value(), correction.revised(),
            ContractCorrections.digest(correction.revised()), prepared.compatibility(),
            DeliveryVerdict.of(checks.check(prepared.candidate())));
   }

   private boolean deliverable(TeamSpaceId teamSpaceId, ContractCorrection correction) {
      return correction.corrected() > 0
            && correction.branch().filter(base -> access.allows(teamSpaceId, base.repository())).isPresent();
   }

   private static String branch(PreparedCorrection prepared) {
      if (prepared.correction().corrected() == 0) {
         return "";
      }
      return new RevisedFile(prepared.path(), prepared.revision()).branch().value();
   }
}
