package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview.Target;
import io.github.qa.foundry.application.proposal.query.ContractCorrections.PreparedCorrection;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.LineDifferences;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.RevisedFile;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link PreviewContractCorrection} (E1.9, E1.15): the pull request the
 * corrected contract would open, its file, diff, why each change, title and
 * body, and whether it can be delivered: only a contract of the team's
 * repository that the team space allows, with at least one finding corrected
 * (E2.4, §11 Isolation); and its compatibility with the current contract, by
 * {@code diff.classifier v1} (E1.14); and the checks of E1.10 on what the pull
 * request would carry, the corrected contract and its title and body, as before
 * any delivery (PRD §19, Prévisualisation avant PR, zone 5). Nothing is
 * written.
 */
public final class PreviewContractCorrectionHandler {
   private static final Target NO_TARGET = new Target("", "", "");

   private final ContractCorrections corrections;
   private final RepositoryAccess access;
   private final DeliveryChecks checks;

   public PreviewContractCorrectionHandler(CorrectContractHandler correct, ClassifyCompatibilityHandler classify,
         RepositoryAccess access, PullRequestLanguages languages, ContractCorrectionWording wording,
         DeliveryChecks checks) {
      this.corrections = new ContractCorrections(correct, classify, languages, wording);
      this.access = access;
      this.checks = checks;
   }

   public ContractCorrectionPreview handle(PreviewContractCorrection query) {
      PreparedCorrection prepared = corrections.prepare(query.teamSpaceId(), query.contract(), query.author());
      ContractCorrection correction = prepared.correction();
      LineDifferences differences = prepared.revision().differences();
      Target target = correction.branch().map(base -> new Target(base.repository().forge().identifier(),
            base.repository().value(), base.branch().value())).orElse(NO_TARGET);
      return new ContractCorrectionPreview(correction.contract(), correction.api().name().value(),
            correction.api().version().value(), correction.source(), correction.path(), target,
            deliverable(query.teamSpaceId(), correction), branch(prepared), differences.added(), differences.removed(),
            differences.stream().map(line -> new DiffLine(LineKind.valueOf(line.change().name()), line.text()))
                  .toList(),
            correction.corrections(), correction.corrected(), prepared.description().title().value(),
            prepared.description().body().value(), correction.revised(),
            ContractCorrections.digest(correction.revised()), prepared.compatibility(), checked(prepared));
   }

   /**
    * The checks of E1.10 on the corrected contract, read as the contract of the
    * delivery (OpenAPI validity, operation keys), and on the pull request title
    * and body (secrets): no APIExamples file leaves with a correction, so none is
    * listed, and a contract is never mistaken for an unrecognised file.
    */
   private DeliveryVerdict checked(PreparedCorrection prepared) {
      ContractCorrection correction = prepared.correction();
      ProposedContent content = new ProposedContent(
            new ProposalSubject(correction.api(), new FileStem(prepared.path().value())), new ProposedFiles(List.of()),
            new CoverageReport(List.of()));
      return DeliveryVerdict.of(checks.check(new DeliveryCandidate(new DeliveryContent(content, prepared.description()),
            Optional.of(new SourceContract(correction.path(), correction.revised())))));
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
