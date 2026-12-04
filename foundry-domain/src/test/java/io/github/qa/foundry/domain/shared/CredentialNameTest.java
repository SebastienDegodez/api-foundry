package io.github.qa.foundry.domain.shared;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * Whether a field name names a credential (§11 Données), glued forms included.
 */
class CredentialNameTest {
   @Test
   void namesACredentialWhateverItsSeparators() {
      List.of("password", "user.password", "newPassword2", "client_secret", "x-api-key", "userPwd", "card.cvv",
            "user.pwd", "userpwd", "loginpwd", "login.userpwd", "ADMINPWD", "pins")
            .forEach(name -> assertTrue(new CredentialName(name).isCredential(), name));
   }

   @Test
   void aShortCredentialWordInsideALongerWordMeansNothing() {
      List.of("shipping", "options", "order.status", "footprint", "customer.id", "spinner")
            .forEach(name -> assertFalse(new CredentialName(name).isCredential(), name));
   }
}
