package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * The delivery of an OpenAPI consolidated from traffic (E2.4, E1.10): its file
 * {@code <flow key>.openapi.yaml}, a character of the key outside ASCII letters
 * and digits written {@code -} so that the name holds in any header, and what
 * the checks read before it leaves, the document as the contract of the
 * delivery; no APIExamples file leaves with it, so none is listed.
 */
record TrafficContractDelivery(ConsolidatedContract contract) {
   static final String VERSION = "0.1.0";
   private static final String EXTENSION = ".openapi.yaml";

   String file() {
      return stem() + EXTENSION;
   }

   private String stem() {
      StringBuilder stem = new StringBuilder();
      contract.flow().chars().map(character -> ascii(character) ? character : '-').forEach(stem::appendCodePoint);
      return stem.isEmpty() ? "traffic" : stem.toString();
   }

   private static boolean ascii(int character) {
      return character >= 'a' && character <= 'z' || character >= '0' && character <= '9' || character == '-';
   }

   DeliveryCandidate candidate() {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of(contract.flow(), VERSION), new FileStem(stem())),
            new ProposedFiles(List.of()), new CoverageReport(List.of()));
      return new DeliveryCandidate(
            new DeliveryContent(content, new PullRequestText(file(), "OpenAPI consolidated from traffic: " + file())),
            Optional.of(new SourceContract(file(), contract.document())));
   }
}
