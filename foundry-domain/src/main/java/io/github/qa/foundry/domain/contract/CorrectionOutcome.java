package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * What became of one finding when its contract was corrected (E1.9, E1.15):
 * corrected; or left as it is because no component is close to the reference,
 * because the place is not written in block YAML, because the contract changed
 * since the audit, or because its rule is never corrected automatically.
 */
public enum CorrectionOutcome {
   CORRECTED, NO_CLOSE_COMPONENT, LAYOUT_NOT_SUPPORTED, CONTRACT_CHANGED, RULE_NOT_CORRECTED;

   /** The outcome as written: {@code no-close-component}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }
}
