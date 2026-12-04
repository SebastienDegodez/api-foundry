package io.github.qa.foundry.application.teamcontext.api;

import java.util.List;

/**
 * Published read model: each entry of the section {@code traffic} of a team
 * space's {@code .foundry/mappings.yaml}, in file order (E2.4, PRD §14).
 */
public record MappedFlows(List<MappedFlow> flows) {
   public MappedFlows {
      flows = List.copyOf(flows);
   }

   /**
    * The service as written, and the name and version of the API it binds it to.
    */
   public record MappedFlow(String service, String apiName, String apiVersion) {
   }
}
