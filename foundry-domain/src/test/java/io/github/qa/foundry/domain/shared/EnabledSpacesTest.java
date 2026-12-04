package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The team spaces an AI provider serves (E4.5, §11 Isolation): every one, or
 * only the named ones (story #57, AC-01 and AC-02).
 */
class EnabledSpacesTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   @Test
   void everySpaceAdmitsEveryTeamSpace() {
      assertTrue(EnabledSpaces.every().admits(PAYMENTS));
      assertTrue(EnabledSpaces.every().admits(CLAIMS));
      assertTrue(EnabledSpaces.every().isEvery());
      assertEquals(List.of(), EnabledSpaces.every().named());
   }

   @Test
   void namedSpacesAdmitOnlyThemselves() {
      EnabledSpaces paymentsOnly = EnabledSpaces.only(List.of(PAYMENTS));

      assertTrue(paymentsOnly.admits(PAYMENTS));
      assertFalse(paymentsOnly.admits(CLAIMS));
      assertFalse(paymentsOnly.isEvery());
      assertEquals(List.of(PAYMENTS), paymentsOnly.named());
      assertFalse(EnabledSpaces.only(List.of()).admits(PAYMENTS));
   }

   @Test
   void twoEnablingsOfTheSameSpacesAreEqual() {
      assertEquals(EnabledSpaces.only(List.of(PAYMENTS)), EnabledSpaces.only(List.of(PAYMENTS)));
      assertEquals(EnabledSpaces.only(List.of(PAYMENTS)).hashCode(), EnabledSpaces.only(List.of(PAYMENTS)).hashCode());
      assertEquals(EnabledSpaces.every(), EnabledSpaces.every());
      assertNotEquals(EnabledSpaces.only(List.of(CLAIMS)).hashCode(), EnabledSpaces.only(List.of(PAYMENTS)).hashCode());
      assertNotEquals(EnabledSpaces.every(), EnabledSpaces.only(List.of(PAYMENTS)));
      assertNotEquals(EnabledSpaces.only(List.of(CLAIMS)), EnabledSpaces.only(List.of(PAYMENTS)));
      assertNotEquals(EnabledSpaces.every(), "*");
   }
}
