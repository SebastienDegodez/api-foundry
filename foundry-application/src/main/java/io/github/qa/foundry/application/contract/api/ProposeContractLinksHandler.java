package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.EditedContract;
import io.github.qa.foundry.domain.contract.AddedLink;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.LinkAddition;
import io.github.qa.foundry.domain.contract.LinkCall;
import io.github.qa.foundry.domain.contract.LinkHeading;
import io.github.qa.foundry.domain.contract.LinkSite;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.stream.IntStream;

/**
 * Handles {@link ProposeContractLinks} (E3.7, E1.15): one link addition per
 * link, applied to the contract's text by the {@link ContractEditor}, every
 * other line kept byte for byte; its description says how many observed
 * {@code Location} headers it is deduced from. A contract the editor cannot
 * read refuses every link. Writes nothing, records nothing.
 */
public final class ProposeContractLinksHandler {
   private final ContractEditor editor;

   public ProposeContractLinksHandler(ContractEditor editor) {
      this.editor = editor;
   }

   public ContractLinksProposal handle(ProposeContractLinks query) {
      List<ContractEdit> additions = query.links().stream().map(ProposeContractLinksHandler::addition)
            .map(ContractEdit.class::cast).toList();
      try {
         EditedContract edited = editor.edit(query.contract(), additions);
         return new ContractLinksProposal(edited.revised(), IntStream.range(0, additions.size())
               .filter(index -> edited.refused().contains(additions.get(index))).mapToObj(query.links()::get).toList());
      } catch (ContractNotReadable unreadable) {
         return new ContractLinksProposal(query.contract(), query.links());
      }
   }

   private static LinkAddition addition(ProposedLinkView link) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      link.parameters().forEach(parameter -> parameters.put(parameter.name(), parameter.expression()));
      return new LinkAddition(new LinkSite(new OperationKey(link.operation()), link.status()),
            new AddedLink(
                  new LinkHeading(link.name(),
                        "Deduced by Foundry from " + link.calls() + " observed Location headers"),
                  new LinkCall(link.targetId(), parameters)));
   }
}
