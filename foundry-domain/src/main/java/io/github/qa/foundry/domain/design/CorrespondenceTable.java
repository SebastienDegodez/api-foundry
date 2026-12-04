package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Arrays;
import java.util.EnumMap;
import java.util.HashMap;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/**
 * The APIs a team space may bind its flows to, each with the names that bind
 * them (E2.4, §14), indexed by rule and by the key of each name, so that
 * binding a flow costs one lookup per rule, whatever the number of APIs. Pure
 * and deterministic.
 */
public final class CorrespondenceTable {
   private final List<ApiCorrespondences> apis;
   private final Map<BindingRule, Map<String, Set<ApiIdentity>>> named;

   public CorrespondenceTable(List<ApiCorrespondences> apis) {
      this.apis = List.copyOf(apis);
      this.named = new EnumMap<>(BindingRule.class);
      this.apis.forEach(api -> api.correspondences().stream().forEach(name -> index(api.api(), name)));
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
      return Arrays.stream(BindingRule.values()).flatMap(rule -> only(rule, flow.key()).stream()).findFirst();
   }

   private void index(ApiIdentity api, Correspondence correspondence) {
      named.computeIfAbsent(correspondence.rule(), rule -> new HashMap<>())
            .computeIfAbsent(correspondence.name().key(), key -> new LinkedHashSet<>()).add(api);
   }

   private Optional<FlowBinding> only(BindingRule rule, String key) {
      Set<ApiIdentity> apisNamed = named.getOrDefault(rule, Map.of()).getOrDefault(key, Set.of());
      return apisNamed.stream().filter(api -> apisNamed.size() == 1).map(api -> new FlowBinding(api, rule)).findFirst();
   }
}
