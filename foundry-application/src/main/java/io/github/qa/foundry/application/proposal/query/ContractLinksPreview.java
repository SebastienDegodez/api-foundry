package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows.DeducedLinkView;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import java.util.List;

/**
 * Read Model: the addition of {@code links} proposed to the contract for the
 * links deduced from traffic that the built workflows chain (E3.7, E1.15): the
 * contract's file name, the links proposed and those refused, the line diff of
 * the patch and the SHA-256 of the patched contract, what its download must
 * still hold. Empty, without link, when none is proposed.
 */
public record ContractLinksPreview(String file, List<DeducedLinkView> links, List<DeducedLinkView> refused,
      int addedLines, int removedLines, List<DiffLine> diff, String digest) {
   public ContractLinksPreview {
      links = List.copyOf(links);
      refused = List.copyOf(refused);
      diff = List.copyOf(diff);
   }

   /** No link proposed. */
   static ContractLinksPreview none() {
      return new ContractLinksPreview("", List.of(), List.of(), 0, 0, List.of(), "");
   }
}
