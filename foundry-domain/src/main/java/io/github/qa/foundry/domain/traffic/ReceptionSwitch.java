package io.github.qa.foundry.domain.traffic;

/**
 * Whether a team space receives traffic (E2.5): switched off, it receives
 * nothing, and the application it observes goes on as before; on unless its
 * team switched it off.
 */
public enum ReceptionSwitch {
   ON, OFF;

   public boolean receives() {
      return this == ON;
   }
}
