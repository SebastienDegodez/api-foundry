package io.github.qa.foundry.domain.design;

/**
 * How a flow is bound to its contract (E2.4, §14), in the order the rules are
 * tried: by the API's own name, by its Microcks label
 * {@code foundry.service-name}, by a line of the team's
 * {@code .foundry/mappings.yaml}.
 */
public enum BindingRule {
   SERVICE_NAME("service-name"), MICROCKS_LABEL("microcks-label"), TEAM_MAPPING("team-mapping");

   private final String identifier;

   BindingRule(String identifier) {
      this.identifier = identifier;
   }

   /** {@code service-name}, {@code microcks-label} or {@code team-mapping}. */
   public String identifier() {
      return identifier;
   }
}
