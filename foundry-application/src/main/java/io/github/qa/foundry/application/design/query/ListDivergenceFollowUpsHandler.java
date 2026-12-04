package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.application.design.port.TeamDivergenceSettings;
import io.github.qa.foundry.application.design.query.DivergenceFollowUps.ApiModeView;
import io.github.qa.foundry.application.design.query.DivergenceFollowUps.RuleTreatmentView;
import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.domain.design.DivergenceRule;
import java.util.Arrays;
import java.util.Comparator;
import java.util.List;

/**
 * Handles {@link ListDivergenceFollowUps} (E2.6, E2.10, §14): one follow-up per
 * divergence the team space sees now, in their order, by the team's divergence
 * settings and the decisions of its journal; the team's mode, update mode, the
 * treatment of each rule of the catalogue and the APIs whose mode it overrides.
 * An alert is computed when read, as the divergences are; nothing is written,
 * no pull request is opened and no pipeline fails.
 */
public final class ListDivergenceFollowUpsHandler {
   private final FollowedDivergences followed;

   public ListDivergenceFollowUpsHandler(ListFieldDivergencesHandler divergences, TeamDivergenceSettings settings,
         DivergenceDecisionJournal journal) {
      this.followed = new FollowedDivergences(divergences, settings, journal);
   }

   public DivergenceFollowUps handle(ListDivergenceFollowUps query) {
      FollowedDivergences.Followed team = followed.of(query.teamSpaceId());
      DivergenceHandling handling = team.handling();
      List<FollowUpView> followUps = team.divergences().stream().map(FollowedDivergences.FollowedDivergence::view)
            .toList();
      return new DivergenceFollowUps(handling.modes().team().identifier(), handling.policy().update().identifier(),
            Arrays.stream(DivergenceRule.values())
                  .map(rule -> new RuleTreatmentView(rule.identifier(),
                        handling.policy().treatments().of(rule).identifier()))
                  .toList(),
            handling.modes().apis().entrySet().stream()
                  .map(api -> new ApiModeView(api.getKey().name().value(), api.getKey().version().value(),
                        api.getValue().identifier()))
                  .sorted(Comparator.comparing(ApiModeView::apiName).thenComparing(ApiModeView::apiVersion)).toList(),
            followUps, (int) followUps.stream().filter(FollowUpView::alert).count());
   }
}
