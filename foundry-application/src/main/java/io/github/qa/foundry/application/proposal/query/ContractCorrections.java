package io.github.qa.foundry.application.proposal.query;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;
import java.util.List;
import java.util.Optional;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibility;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Prepares the pull request of a contract correction (E1.9, E1.15): Contract
 * governance corrects the contract, after its audit or to its traffic (E2.10,
 * E2.13); its file gives the line differences and, when something is corrected,
 * the branch; the title and body are written in the team space's pull request
 * language. Nothing is written.
 */
public final class ContractCorrections {
   private final ClassifyCompatibilityHandler classify;
   private final PullRequestLanguages languages;

   public ContractCorrections(ClassifyCompatibilityHandler classify, PullRequestLanguages languages) {
      this.classify = classify;
      this.languages = languages;
   }

   /**
    * A contract corrected by Contract governance, its compatibility with the
    * current one (E1.14), its file revision and its pull request text in the team
    * space's language.
    */
   public PreparedCorrection prepared(TeamSpaceId teamSpaceId, ContractCorrection correction, Words words) {
      ContractCompatibility compatibility = classify
            .handle(new ClassifyCompatibility(correction.current(), correction.revised()));
      return new PreparedCorrection(correction, compatibility, new DocumentPath(correction.path()),
            new FileRevision(correction.current(), correction.revised()),
            words.of(languages.of(teamSpaceId), correction, compatibility));
   }

   /** The title and body of the pull request of a correction, in a language. */
   @FunctionalInterface
   public interface Words {
      PullRequestText of(Language language, ContractCorrection correction, ContractCompatibility compatibility);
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

   /**
    * The digest of a prepared correction: of its corrected text and of the
    * repository, branch and file path its pull request would target, so that a
    * preview of the same text for another target never opens a pull request there.
    */
   public static String digest(PreparedCorrection prepared) {
      String target = prepared.correction().branch().map(base -> base.repository().forge().identifier() + "\n"
            + base.repository().value() + "\n" + base.branch().value()).orElse("");
      return digest(target + "\n" + prepared.path().value() + "\n" + prepared.correction().revised());
   }

   /** A contract correction ready for its preview or its pull request. */
   public record PreparedCorrection(ContractCorrection correction, ContractCompatibility compatibility,
         DocumentPath path, FileRevision revision, PullRequestText description) {
      /**
       * What the checks of E1.10 read before the pull request opens: the corrected
       * text as the contract of the delivery (OpenAPI validity, operation keys), the
       * title and body (secrets). No APIExamples file leaves with a correction, so
       * none is listed, and the contract is never taken for an unrecognised file. The
       * preview shows the report; the pull request opens only on one without failure.
       */
      public DeliveryCandidate candidate() {
         ProposedContent content = new ProposedContent(new ProposalSubject(correction.api(), fileStem()),
               new ProposedFiles(List.of()), new CoverageReport(List.of()));
         return new DeliveryCandidate(new DeliveryContent(content, description),
               Optional.of(new SourceContract(correction.path(), correction.revised())));
      }

      /** The file name without its folders nor its extension: {@code order-api}. */
      private FileStem fileStem() {
         String name = correction.path().substring(correction.path().lastIndexOf('/') + 1);
         int extension = name.lastIndexOf('.');
         return new FileStem(extension > 0 ? name.substring(0, extension) : name);
      }
   }
}
