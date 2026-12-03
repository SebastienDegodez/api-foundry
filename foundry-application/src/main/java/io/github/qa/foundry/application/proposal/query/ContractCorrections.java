package io.github.qa.foundry.application.proposal.query;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;

import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.CorrectContract;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Prepares the pull request of a contract correction (E1.9, E1.15): Contract
 * governance corrects the contract; its file gives the line differences and,
 * when a finding is corrected, the branch; the title and body are written in
 * the team space's pull request language. Nothing is written.
 */
public final class ContractCorrections {
   private final CorrectContractHandler correct;
   private final PullRequestLanguages languages;
   private final ContractCorrectionWording wording;

   public ContractCorrections(CorrectContractHandler correct, PullRequestLanguages languages,
         ContractCorrectionWording wording) {
      this.correct = correct;
      this.languages = languages;
      this.wording = wording;
   }

   /** The corrected contract, its file revision and its pull request text. */
   public PreparedCorrection prepare(TeamSpaceId teamSpaceId, String contract, Reviewer author) {
      ContractCorrection correction = correct.handle(new CorrectContract(teamSpaceId, contract));
      Language language = languages.of(teamSpaceId);
      return new PreparedCorrection(correction, new DocumentPath(correction.path()),
            new FileRevision(correction.current(), correction.revised()), new PullRequestText(
                  wording.title(language, correction.path()), wording.body(language, author.name(), correction)));
   }

   /**
    * The SHA-256 of a corrected text, in hexadecimal: what a preview shows and the
    * pull request must still hold.
    */
   public static String digest(String revised) {
      try {
         return HexFormat.of()
               .formatHex(MessageDigest.getInstance("SHA-256").digest(revised.getBytes(StandardCharsets.UTF_8)));
      } catch (NoSuchAlgorithmException everyJavaPlatformHasIt) {
         throw new IllegalStateException(everyJavaPlatformHasIt);
      }
   }

   /** A contract correction ready for its preview or its pull request. */
   public record PreparedCorrection(ContractCorrection correction, DocumentPath path, FileRevision revision,
         PullRequestText description) {
   }
}
