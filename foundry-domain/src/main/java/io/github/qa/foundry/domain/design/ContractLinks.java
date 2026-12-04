package io.github.qa.foundry.domain.design;

import java.util.List;

/** The {@code links} of a success response, in contract order. */
public record ContractLinks(List<ContractLink> links) {
   public ContractLinks {
      links = List.copyOf(links);
   }
}
