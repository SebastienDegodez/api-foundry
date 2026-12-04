package io.github.qa.foundry.domain.design;

/**
 * One name that binds a flow to an API, and the rule it comes from (E2.4):
 * {@code microcks-label} {@code orders-svc}.
 */
public record Correspondence(BindingRule rule, FlowName name) {
   /** Whether it binds that flow by that rule. */
   boolean binds(BindingRule tried, FlowName flow) {
      return rule == tried && name.sameAs(flow);
   }
}
