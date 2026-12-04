package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinks;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.TeamLinks.TeamLinkView;
import io.github.qa.foundry.domain.design.ContractLink;
import io.github.qa.foundry.domain.design.LinkParameter;
import io.github.qa.foundry.domain.design.LinkSource;
import io.github.qa.foundry.domain.design.LinkTarget;
import io.github.qa.foundry.domain.design.ProducerLink;
import io.github.qa.foundry.domain.design.ProducerLinks;
import io.github.qa.foundry.domain.design.TracedLink;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowOperation;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

/**
 * The links a team space declares in its dictionary (E3.4), asked of Team
 * context, as links of origin {@code dictionary} between operations the
 * contract holds; an entry whose operation or target the contract does not hold
 * links nothing.
 */
final class TeamDeclaredLinks {
   private final RetrieveTeamLinksHandler links;

   TeamDeclaredLinks(RetrieveTeamLinksHandler links) {
      this.links = links;
   }

   ProducerLinks of(TeamSpaceId teamSpaceId, WorkflowContract contract) {
      List<OperationKey> held = contract.operations().operations().stream().map(WorkflowOperation::key).toList();
      return new ProducerLinks(links.handle(new RetrieveTeamLinks(teamSpaceId)).links().stream()
            .map(TeamDeclaredLinks::declared).filter(link -> held.contains(link.operation())
                  && link.link().link().target().operation().filter(held::contains).isPresent())
            .toList());
   }

   private static ProducerLink declared(TeamLinkView link) {
      return new ProducerLink(new OperationKey(link.operation()),
            new TracedLink(
                  new ContractLink(new LinkTarget(Optional.empty(), Optional.of(new OperationKey(link.target()))),
                        link.parameters().stream()
                              .map(parameter -> new LinkParameter(parameter.name(), parameter.expression())).toList()),
                  LinkSource.DICTIONARY));
   }
}
