package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * Read model of {@link ListDivergenceFollowUps} (E2.6, E2.10, E2.13): the
 * team's mode and update mode, the treatment of each rule, the APIs whose mode
 * it overrides, the follow-up of each divergence it sees, and how many raise an
 * alert. Nothing fails, nothing is opened by itself.
 */
public record DivergenceFollowUps(String mode, String update, List<RuleTreatmentView> rules, List<ApiModeView> apis,
      List<FollowUpView> followUps, int alerts) {
   public DivergenceFollowUps {
      rules = List.copyOf(rules);
      apis = List.copyOf(apis);
      followUps = List.copyOf(followUps);
   }

   /** The treatment of one rule of the catalogue (E2.6). */
   public record RuleTreatmentView(String rule, String treatment) {
   }

   /** One API whose mode the team overrides (E2.10). */
   public record ApiModeView(String apiName, String apiVersion, String mode) {
   }
}
