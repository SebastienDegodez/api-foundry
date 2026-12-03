package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * The candidate examples observed traffic gives each API of a team space, and
 * the contract sources that did not answer ({@code microcks}, {@code git})
 * (E2.3, §11 Innocuité).
 */
public record TrafficCandidateList(List<ApiTrafficCandidates> apis, List<String> unreached) {
   public TrafficCandidateList {
      apis = List.copyOf(apis);
      unreached = List.copyOf(unreached);
   }
}
