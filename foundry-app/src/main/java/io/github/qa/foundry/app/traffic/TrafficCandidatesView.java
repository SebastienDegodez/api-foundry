package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidateList;
import io.github.qa.foundry.domain.design.Example;
import java.util.List;

/**
 * The APIs of the caller's team space that received traffic, each with its
 * candidate examples (E2.3), and the contract sources that did not answer.
 */
public record TrafficCandidatesView(List<ApiCandidates> apis, List<String> unreached) {
   /**
    * One API: where its contract was read, whether its owner is unknown (not in a
    * repository bound to the team space: shown, never proposed), how many
    * candidates on how many operations, how many incomplete.
    */
   public record ApiCandidates(String apiName, String apiVersion, String source, boolean ownerUnknown, long candidates,
         long operations, long incomplete) {
   }

   static TrafficCandidatesView of(TrafficCandidateList list) {
      return new TrafficCandidatesView(list.apis().stream().map(TrafficCandidatesView::api).toList(), list.unreached());
   }

   private static ApiCandidates api(ApiTrafficCandidates api) {
      return new ApiCandidates(api.api().name().value(), api.api().version().value(), api.source(), !api.owned(),
            api.examples().stream().count(), api.examples().stream().map(Example::operation).distinct().count(),
            api.examples().stream().filter(example -> !example.values().notes().isEmpty()).count());
   }
}
