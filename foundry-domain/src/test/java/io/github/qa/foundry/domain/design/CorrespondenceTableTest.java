package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The binding of a flow to its contract (E2.4, §14): by the API's name, else
 * its Microcks label, else a line of the team's mappings; a rule that names two
 * APIs binds nothing and the next decides.
 */
class CorrespondenceTableTest {
   private static final ApiIdentity PASTRY_2 = ApiIdentity.of("API Pastry", "2.0");
   private static final ApiIdentity PASTRY_1 = ApiIdentity.of("API Pastry", "1.0");
   private static final ApiIdentity ORDERS = ApiIdentity.of("Order API", "1.3");

   @Test
   void aNameReadsLowerCaseEachRunOfOtherCharactersOneDash() {
      assertEquals(List.of("api-pastry", "api-pastry", "api-pastry", "-orders-svc-", "commande-é1"),
            List.of(new FlowName("API Pastry").key(), new FlowName("api_pastry").key(),
                  new FlowName(" api -- pastry ").key(), new FlowName("(orders svc)").key(),
                  new FlowName("Commande É1").key()));
      assertEquals(true, new FlowName("API_Pastry").sameAs(new FlowName("api-pastry")));
      assertEquals(false, new FlowName("api-pastry").sameAs(new FlowName("apipastry")));
   }

   @Test
   void theApiNameBindsFirstThenTheLabelThenTheMapping() {
      CorrespondenceTable table = new CorrespondenceTable(
            List.of(api(PASTRY_2, correspondence(BindingRule.SERVICE_NAME, "API Pastry")),
                  api(ORDERS, correspondence(BindingRule.SERVICE_NAME, "Order API"),
                        correspondence(BindingRule.MICROCKS_LABEL, "orders-svc"),
                        correspondence(BindingRule.TEAM_MAPPING, "api-pastry"))));

      assertEquals(Optional.of(new FlowBinding(PASTRY_2, BindingRule.SERVICE_NAME)),
            table.bind(new FlowName("api-pastry")));
      assertEquals(Optional.of(new FlowBinding(ORDERS, BindingRule.MICROCKS_LABEL)),
            table.bind(new FlowName("Orders_Svc")));
      assertEquals(Optional.empty(), table.bind(new FlowName("loyalty-svc")));
   }

   @Test
   void aRuleNamingTwoApisBindsNothingAndTheNextDecides() {
      CorrespondenceTable table = new CorrespondenceTable(List.of(
            api(PASTRY_1, correspondence(BindingRule.SERVICE_NAME, "API Pastry"),
                  correspondence(BindingRule.TEAM_MAPPING, "api-pastry")),
            api(PASTRY_2, correspondence(BindingRule.SERVICE_NAME, "API Pastry"))));

      assertEquals(Optional.of(new FlowBinding(PASTRY_1, BindingRule.TEAM_MAPPING)),
            table.bind(new FlowName("api-pastry")));
      assertEquals(Optional.empty(),
            new CorrespondenceTable(List.of(api(PASTRY_1, correspondence(BindingRule.SERVICE_NAME, "API Pastry")),
                  api(PASTRY_2, correspondence(BindingRule.SERVICE_NAME, "API Pastry"))))
                  .bind(new FlowName("api-pastry")));
   }

   @Test
   void oneApiListedTwiceIsStillOneApi() {
      CorrespondenceTable table = new CorrespondenceTable(
            List.of(api(ORDERS, correspondence(BindingRule.TEAM_MAPPING, "orders-svc")),
                  api(ORDERS, correspondence(BindingRule.TEAM_MAPPING, "orders-svc"))));

      assertEquals(Optional.of(new FlowBinding(ORDERS, BindingRule.TEAM_MAPPING)),
            table.bind(new FlowName("orders-svc")));
      assertEquals(2, table.stream().count());
   }

   @Test
   void correspondencesAreComparedByValue() {
      Correspondences first = new Correspondences(List.of(correspondence(BindingRule.SERVICE_NAME, "Order API")));
      assertEquals(first, new Correspondences(List.of(correspondence(BindingRule.SERVICE_NAME, "Order API"))));
      assertEquals(first.hashCode(),
            new Correspondences(List.of(correspondence(BindingRule.SERVICE_NAME, "Order API"))).hashCode());
      assertNotEquals(first, new Correspondences(List.of()));
      assertNotEquals(first, "Order API");
      assertEquals(List.of("service-name", "microcks-label", "team-mapping"),
            List.of(BindingRule.values()).stream().map(BindingRule::identifier).toList());
   }

   private static ApiCorrespondences api(ApiIdentity api, Correspondence... correspondences) {
      return new ApiCorrespondences(api, new Correspondences(List.of(correspondences)));
   }

   private static Correspondence correspondence(BindingRule rule, String name) {
      return new Correspondence(rule, new FlowName(name));
   }
}
