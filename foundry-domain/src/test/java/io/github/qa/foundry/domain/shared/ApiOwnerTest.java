package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * An owner Foundry cannot tell (API ownership rule, fail closed): it is neither
 * common nor any team's, admits no team, refuses every change with its own
 * refusal, while a known owner keeps its rules.
 */
class ApiOwnerTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final RepositoryName ORDER_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/order-api");

   @Test
   void anUnknownOwnerIsNeitherCommonNorAnyTeamsAndAdmitsNoTeam() {
      ApiOwner unknown = ApiOwner.unknown();

      assertEquals(List.of(false, true, false, List.of()),
            List.of(unknown.isCommon(), unknown.isUnknown(), unknown.admits(PAYMENTS), unknown.teams()));
      assertEquals(OwnerKnowledge.UNKNOWN, unknown.knowledge());
   }

   @Test
   void anUnknownOwnerRefusesEveryChangeOfTheApiWithItsOwnRefusal() {
      ApiOwnerUnknown refusal = assertThrows(ApiOwnerUnknown.class,
            () -> ApiOwner.unknown().requireChangeBy(PAYMENTS, ORDER_API));

      assertSame(ORDER_API, refusal.api());
      assertEquals("ApiOwnerUnknown", refusal.getMessage());
      assertThrows(RepositoryOwnedByAnotherTeam.class,
            () -> ApiOwner.unknown().requireChangeBy(PAYMENTS, ORDER_REPOSITORY));
   }

   @Test
   void aKnownOwnerIsNeverUnknownAndKeepsItsRules() {
      ApiOwner owned = ApiOwner.of(List.of(PAYMENTS));

      assertEquals(List.of(false, false, true), List.of(owned.isUnknown(), owned.isCommon(), owned.admits(PAYMENTS)));
      assertEquals(List.of(true, false, true),
            List.of(ApiOwner.common().isCommon(), ApiOwner.common().isUnknown(), ApiOwner.common().admits(PAYMENTS)));
      assertFalse(owned.admits(new TeamSpaceId("orders-team")));
      assertTrue(ApiOwner.common().equals(ApiOwner.of(List.of())));
      assertFalse(ApiOwner.common().equals(ApiOwner.unknown()));
      owned.requireChangeBy(PAYMENTS, ORDER_API);
      assertThrows(ApiOwnedByAnotherTeam.class, () -> owned.requireChangeBy(new TeamSpaceId("orders-team"), ORDER_API));
   }

   @Test
   void anOwnerAlwaysSaysWhetherItIsKnownAndAnUnknownOneNamesNoTeam() {
      assertThrows(NullPointerException.class, () -> new ApiOwner(List.of(PAYMENTS), null));
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new ApiOwner(List.of(PAYMENTS), OwnerKnowledge.UNKNOWN));
      assertEquals("an unknown owner names no team", refusal.getMessage());
      assertEquals(List.of(PAYMENTS), new ApiOwner(List.of(PAYMENTS), OwnerKnowledge.KNOWN).teams());
   }
}
