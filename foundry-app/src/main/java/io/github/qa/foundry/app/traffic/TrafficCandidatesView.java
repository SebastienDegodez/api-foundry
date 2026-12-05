package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidateList;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The APIs of the caller's team space that received traffic, each with its
 * candidate examples (E2.3), and the contract sources that did not answer.
 */
public record TrafficCandidatesView(List<ApiCandidates> apis, List<String> unreached) {
   private static final String INCOMPLETE = "IncompleteExchange";

   /**
    * One API: where its contract was read, the team spaces it belongs to (none:
    * common), whether the caller's team may propose its candidates (its own or a
    * common API: another team's, or one whose owner is unknown, are shown, never
    * proposed: no owner team and not common), how many candidates on how many
    * operations, how many incomplete, and how many calls were left out because the
    * contract already had the most classes it keeps (E2.16).
    */
   public record ApiCandidates(String apiName, String apiVersion, String source, List<String> owners, boolean common,
         boolean changeable, long candidates, long operations, long incomplete, long leftOut) {
   }

   static TrafficCandidatesView of(TrafficCandidateList list, TeamSpaceId caller) {
      return new TrafficCandidatesView(list.apis().stream().map(api -> api(api, caller)).toList(), list.unreached());
   }

   private static ApiCandidates api(ApiTrafficCandidates api, TeamSpaceId caller) {
      return new ApiCandidates(api.api().name().value(), api.api().version().value(), api.source(),
            api.owner().teams().stream().map(TeamSpaceId::value).toList(), api.owner().isCommon(),
            api.owner().admits(caller), api.examples().stream().count(),
            api.examples().stream().map(Example::operation).distinct().count(),
            api.examples().stream().filter(TrafficCandidatesView::incomplete).count(), api.cases().leftOutCalls());
   }

   /**
    * Whether its response came without body: noted {@code IncompleteExchange}, a
    * note {@code OutsideContract} is no incompleteness (E2.16).
    */
   private static boolean incomplete(Example example) {
      return example.values().notes().stream().anyMatch(note -> INCOMPLETE.equals(note.reason()));
   }
}
