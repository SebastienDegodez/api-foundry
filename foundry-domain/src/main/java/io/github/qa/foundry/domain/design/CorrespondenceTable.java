package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The APIs a team space may bind its flows to, each with the names that bind
 * them (E2.4, §14). Pure and deterministic.
 */
public final class CorrespondenceTable {
   private final List<ApiCorrespondences> apis;

   public CorrespondenceTable(List<ApiCorrespondences> apis) {
      this.apis = List.copyOf(apis);
   }

   public Stream<ApiCorrespondences> stream() {
      return apis.stream();
   }

   /**
    * The API that flow is bound to: the rules in their order, the first that names
    * exactly one API binding it; a rule that names two APIs or more binds nothing,
    * and the next decides. None when no rule binds it.
    */
   public Optional<FlowBinding> bind(FlowName flow) {
      return Arrays.stream(BindingRule.values()).flatMap(rule -> only(rule, flow).stream()).findFirst();
   }

   private Optional<FlowBinding> only(BindingRule rule, FlowName flow) {
      List<FlowBinding> named = apis.stream().filter(api -> api.correspondences().bind(rule, flow))
            .map(api -> new FlowBinding(api.api(), rule)).distinct().toList();
      return named.stream().filter(binding -> named.size() == 1).findFirst();
   }
}
