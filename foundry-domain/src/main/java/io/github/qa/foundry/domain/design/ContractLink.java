package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * One {@code links} entry of a success response (E3.4): the operation it leads
 * to and the value it gives each parameter, a runtime expression.
 */
public record ContractLink(LinkTarget target, List<LinkParameter> parameters) {
   public ContractLink {
      parameters = List.copyOf(parameters);
   }
}
